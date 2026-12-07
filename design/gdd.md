# Metr0niks GDD

Updated Dec 7, 2026 · @kr0

Metr0niks is the game; Hardlight is its build, no longer a prototype. This document describes the game as it plays today. It holds rules and design only. The reasons behind each rule are in the [decision history](../decisions/gdd-decisions.md), how it is built is in the [TDD](tdd.md) and the [Hardlight build spec](prototypes/hardlight.md), designed content not yet in the game is in the [backlog](backlog.md), and ideas not adopted are in [proposals](proposals.md). Distances are in metres and speeds in metres per second, as the player experiences them. Every number is a tuning value and can move. Anything not in the game on main yet is tagged **In progress** (being built on a branch or behind a switch) or **Planned** (accepted, not started), with its decision; everything untagged plays on main.

## Overview

Metr0niks is a third-person co-op mech extraction brawler set in a megacity that covers the whole world. You pilot a scrap-built mech through a State district: you drive and shoot in real time, land your heavy weapon on a timing hit, hack the city's grid with Netsight, and tear the district down around the State's security forces. Then you fight your way to the district's Uplink, bring down the boss that answers the alarm (the Juggernaut, or the Warden in the Foundry Belt), then hold the ground round the Uplink while the Krew patches in and pulls you out. Scrap you carry out rebuilds your mech for the next, harder district.

**Pillars**

- **Every part is a tradeoff.** Each part changes power, armour, speed, weight and heat, so a bigger gun makes you slower and hotter. Upgrades sharpen a weapon; they never add raw stats.
- **The city is a weapon.** Pillars and overpass spans are as deadly as your guns, a collapse can hit you too, and Netsight turns the grid against its owners.
- **Drive in real time, hit on the beat.** Movement and light guns never pause; the heavy weapon charges on its own and rewards a well-timed release.
- **Scrap only counts if you get out.** A mission's scrap is banked only when you extract, and enemies race you for the pods that keep you alive.
- **Lose the run, keep the garage.** Dying sends the climb back to its start, but parts, upgrades and banked scrap stay, so every climb starts stronger.
- **Better with a partner.** Every system works solo, and co-op adds to it: Tandem Perfects, one pilot holding a shield while the other flanks.

**Audience:** players who want a fast, arcade-like action game with good music: fans of Sonic, Jet Set Radio, Risk of Rain, the GameCube mech games and a little Mega Man.

**Platform and scope:** PC (Windows, Linux) and the web, keyboard and mouse. One mode, missions, played solo or in two-player co-op, one mech per player, inside a campaign of ops on a city map (see The campaign; today ops 1 and 2, the Undercity and the Foundry Belt, are playable). Each mission plays on its district's hand-made map; where enemies land and when pods fall are drawn from a seed.

**Non-goals:** no PvP, no other modes, no touch or phone controls, no accounts or server-held saves, no map damage that carries between missions, no colour-blind modes yet.

## World and story

Metr0niks is the name of the game and of its world: a sprawling city that covers the planet, with very little wilderness left. It is run by **The State** and its open cronies, the **megacorps**. Their security forces (riot drones, police walkers, rooftop snipers) keep the districts orderly; their Uplinks, lit comms towers on the skyline, tie every district to the State's grid.

The **Krew** is one of the renegade factions that fight back: like-minded libertarians from the favelas and the underbelly who oppose the State, want people to be free, and scrap mechs together out of what the city throws away. The player pilots one of those mechs.

- **Cast:** Dao Mandela, the fixer who runs the Krew's garage; Dz33, the Krew's hacker and the voice in the pilot's ear, who runs Netsight; Spooky J, the Krew's mechanic; and the player.
- **What a mission is:** a strike on a State or megacorp district. In First Light and a Liberation the Krew takes one block and holds it against the State. In an Uplink raid the Krew tears the district down for scrap, then hacks its Uplink. The State answers with a boss: the Juggernaut, or in the Foundry Belt the Warden. Once the boss falls and the Krew holds the ground round the Uplink, the Uplink goes Krew and the pilots are pulled out.
- **The Krew's campaign** ([GDD-D172](../decisions/gdd-decisions.md), [LORE-D13](../decisions/lore-decisions.md)): Metr0niks is a city the size of a planet, and the Krew works its way across it district by district, each with one goal. **1. Undercity:** take the Krew's first Uplink, so the Krew's network signal can broadcast. **2. Foundry Belt:** strike the heart of the State's energy and its mega-factory, to cripple the State's ability to make weapons. **3. Ministry Core** (brutalist, the State's centre): destroy the State's broadcast antennae, so the drones across Metr0niks lose their link to central command, then broadcast the Krew's message of liberation from the Ministry Core's Uplink. **4. Glass Quarter:** with the State's drones cut loose, the Krew moves on the megacorps' towers. (The Ministry Core before the Glass Quarter, and the Glass Quarter's goal, are **Proposed** until kr0 confirms, [GDD-D172](../decisions/gdd-decisions.md) (5); the drones going dark is story only, no rule yet.)
- **Scrap** is the Krew's only wealth, the **garage** is a garage in the underbelly, and **Netsight** is how the Krew turns the State's grid against it.

The [lore bible](../lore/bible.md) is the source of truth for the fiction ([index](../lore/INDEX.md)). This GDD names lore entries by id (`place.the-city`, `faction.government`, `faction.crew`, `faction.megacorps`, `place.extraction-point`, `enemy.juggernaut`) and never retells them.

## Core loop

- **Mission:** drop in, do the mission's job, extract. In **First Light** the job is to break the State's cameras and patrol drones and then hold a block through three waves; in a **Liberation** it is to hold a block of the district through five waves; in an **Uplink raid** it is to splice the relays, hack the Uplink terminal to bring in its boss, then hold the zone while it charges and kill the boss. Extracting banks the scrap you carry and moves you on. Dying loses the mission's scrap.
- **Op:** each district is distinct, and the Krew takes it in one **op**: a series of missions across the district, a fixed route of missions and Unknown stops that ends in its Uplink raid. A mission is one of five types: **First Light**, **Liberation**, **Uplink raid**, **Convoy** or **Sabotage**. First Light is the onboarding mission and sits only at the start of op 1; the Liberation is kept for later ops. Completing a district's op unlocks the next district. A new save starts with op 1, the Undercity's, at tuning 1: **First Light**, the first mission a pilot ever goes on, then an Unknown stop, then the Undercity's Uplink raid. A solo pilot's first First Light is the tutorial (see First Light's training). The Uplink raid's extract takes the Undercity's Uplink node and opens the **city map**. A lost mission loses the op, which starts over (see The campaign, Op rules).
- **Garage:** the Krew's home base, where every op starts and ends. Before an op, buy parts from Spooky J's parts list and spend banked scrap on weapon upgrades, Netsight upgrades and repairs, and pick your Netsight powers. Once an op's first mission is done, nothing is refitted until the op ends or is left.
- **Climb (being replaced by ops):** tuning steps 1 to 5, each a new district draw with more and tougher enemies; extracting step 5 wins the climb, and a death sends it back to step 1. A solo pilot no longer reaches it: the garage's button opens the city map. A co-op room whose host has taken the Undercity's op and has no op in progress still plays the climb, and so does the dev console's `level N`. Ops replace it ([GDD-D123](../decisions/gdd-decisions.md), [GDD-D124](../decisions/gdd-decisions.md)).

## The mission

### Waves

The State fights in waves only in First Light (three) and a Liberation (five): waves round its zone (see First Light and Liberation). An Uplink raid counts no wave: a steady stream comes from the drop, each splice lands a response, and the hack brings the boss and its adds (see The Uplink raid). Both mission types use one table:

| Roster | Drones | Walkers | Elite | Snipers | Tick drones | Bulwarks | Boss |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Wave 1 | 4 | 0 | 0 | 0 | 0 | 0 | |
| Wave 2 | 4 | 2 | 0 | 0 | 0 | 0 | |
| The first splice's response | 2 | 1 | 0 | 0 | 3 | 0 | |
| Wave 3; the second splice's response | 2 | 0 | 1 | 0 | 2 | 0 | |
| Wave 4; the third splice's response | 3 | 1 | 0 | 0 | 3 | 1 | |
| An Uplink raid's boss and its adds | 3 | 1 | 0 | 1 | 3 | 1 | Juggernaut |
| Wave 5 | 3 | 1 | 1 | 1 | 3 | 1 | |

These are tuning 1's counts; they grow with the op tuning (see Op tuning). Each of First Light's and a Liberation's first two waves teaches one thing: wave 1 to dash and shoot, wave 2 the heavy, since walkers reward a charged, Perfect-timed heavy. Wave 3 and the second splice's response always hold an Elite, and so does wave 5. An Uplink raid's boss lands by the Uplink terminal 8 s after it is activated: the Juggernaut, or the Warden at the Foundry Belt's Uplink.

- **Drop-in:** enemies drop from the sky one every 1.5 s: the boss first, then Elites, Bulwarks, walkers, snipers, drones, and finally the tick drones as one pack. Each lands on open ground away from the mechs. Mobs keep a margin past touching as they close in (walkers, Bulwarks and bosses 3.5 m, drones 2.5 m, ticks 2.2 m), easing apart over about half a second, so a crowd never stacks into one blob; ticks keep apart from walkers too.
- **The first ticks:** the first wave or response that holds ticks (wave 3 of First Light or a Liberation, an Uplink raid's first splice response) opens with its tick pack, and Spooky J tells the pilot to dash them off when the first ticks land and again the first time one latches on.
- **Three groups:** waves 4 and 5 and the third splice's response land in three groups with a 6 s lull between ([GDD-D155](../decisions/gdd-decisions.md)): Elites, walkers and half the drones first; then Bulwarks, snipers and the other drones; then the tick pack. The next group lands 6 s after no unit of the wave or response is left alive. The total never changes. Waves 1 to 3 and the first two responses land as one drop; the boss's adds land as The Uplink raid says.
- **First shots:** wave 1's drones, and the two drones that open an Uplink raid at tuning 1, hold their fire for 4 s after they land, so a new pilot sees them before they shoot.
- **Wave units:** only the wave's own units belong to it: called drones, response drones from a garrison, trickle units, Alert Level patrols, vault squads and relay guards are not wave units, and they keep hunting.
- **Kill count:** each Liberation wave ends on a count equal to its roster when it starts, wave 5 included; killing any mob (a wave unit, an Alert Level patrol, a called drone; never a boss) takes one off. Once the count is met nothing more of the wave lands, and its units still up keep hunting, holding no wave and paying as normal. If every wave unit is down before the count is met (one lost to the map), the count is met. The wave ends when its count is met and its segment of the zone is full (see Liberation).
- **The last few:** once two or fewer enemies of the wave (or splice response) itself are left, or 20 s after its last drop, the rest are marked on the HUD and hunt the mechs. A straggler that can't reach the fight drops in again near the mechs, out of their sight, so a wave never stalls.

### Liberation

A Liberation is King of the Hill: the Krew takes one block of the district and holds it through five waves. It is a mission kept for later ops; op 1 does not use it.

- **The zone:** a hand-placed zone on the map, 25 m in radius, with the Uplink zone's height band (see Inside the zone).
- **The waves:** wave 1 is called when a mech first enters the zone or 12 s after the drop (in First Light, 12 s after the secure-the-area step begins). Waves land 55 to 80 m round the zone, each from another side than the last, wave 1 in sight of it. Each wave's side is called 3 s before it lands, with a red arc on the zone's ring and an edge arrow. In First Light, as waves 1 and 2 are called, the Krew says one short line naming the wave's lesson (see First Light).
- **The fill:** the zone fills in five segments of 20 s each, 100 s in all, while every living, standing mech is inside; with only some inside it fills at that share, as the Uplink's charge. It pauses with nobody inside or while a wave unit on the ground stands inside it, and it never drains. A unit stops contesting the zone after 15 s inside, so a stuck or shielded one cannot hold the fill for ever; drones in the air and a tick drone latched on a mech never contest it. **Wave n ends only when its kill count is met and segment n is full**; until then the fill stops at the segment's end. Then a breather, 5 s after waves 1 and 2 and 8 s from wave 3 on, and the next wave.
- **The State's cameras:** three State security cameras watch the zone: 30 to 55 m from its centre (outside its edge, inside the ring the waves land on), 6 to 12 m up on a wall or a pole facing the zone, one toward each of the three sides the waves come from, each in clear sight of the zone's edge at street level, and all three in sight of the street from the insertion or of the zone's near edge. One hit from any weapon (the gun, the heavy, a blast) breaks one, as a vault camera, for the same 2 Alert Level points. They can be broken at any time, before wave 1, between waves or during one; they never hold the waves back. A broken camera's side is shaded on the zone's ring; it does not tell which side a wave comes from, since each wave's side is still drawn at random. Each standing camera carries a world marker and an edge arrow off screen, and shows on the Netsight map. The cameras are large (about 1.6 times a vault's) so they read as targets: each throws a red-amber spotlight that sweeps slowly back and forth, about 35° each way over about 7 s (held still with reduced effects). The beam is for show and does nothing to the game: it spots no one and raises no alarm. A broken camera's beam goes off and it droops, a siren sounds, and a patrol of 2 to 4 enemies (by the Alert Level, never an Elite) lands 12 to 40 m from it on ground a mech can walk to. They are normal Alert Level patrol units: they hunt the mechs, add nothing to the wave's count and do not hold LIBERATED.
- **LIBERATED** needs three things: the fill at 100%, wave 5 ended and every camera down. Then every living pilot gets a bounty of 30 scrap × the op tuning's scrap scale into mission scrap, once per run of the op; Alert Level patrols stop landing; and the Extract prompt runs as in an Uplink raid (6 s, Enter). If the fill is full while a camera stands, the bar holds full and never drains, nobody need stay in the zone, the line reads BREAK THE CAMERAS (the camera pips count those left) and the Alert Level's patrols keep coming, its time counting double; LIBERATED comes the moment the last camera falls.
- **The rest:** no relays, terminal, boss or Uplink node. Of the State vaults only band 2's opens; the others stay sealed. Pods land 15 to 40 m from the zone's centre. On a Sweep the bounty and every other Liberation scrap source pay the Sweep's share. A Liberation is never on the climb, and a wipe loses it as any mission.

### First Light's training

A solo pilot's first First Light in a campaign opens with training. The Krew needs the block by the insertion cleared, and the pilot's mech is the only one they have; Dz33 talks the pilot through it. Five beats run in order along the street from the insertion to the zone, before any wave:

1. **MOVE:** walk to a mark about 25 m out. The camera view key (T) is taught on a key pill at the start of this beat.
2. **JET AND DASH:** one jump-jet and one dash (jets only, on legs that cannot dash).
3. **SHOOT:** two State riot drones hover 30 to 40 m ahead.
4. **HEAVY:** one State walker walks out with 80 armour, so a Perfect kills it. The heavy's bar starts full and refills in 2 s during the beat, and the light gun does a quarter of its damage to the walker until a heavy has landed. **The beat passes only on a Good or Perfect heavy hit**; a Miss gets Dz33's one-second count and another try, and a walker lost to the gun or knocked away is replaced by one more under the same rule.
5. **HOLD E:** splice a Krew junction box at the zone's near edge. It has a relay's reach, line and hold, but no guards, alarm, noise or response, and it counts as no relay. Spliced, the street's lamps turn Krew pink and the State's cameras show.

- **The HUD reveals itself** ([GDD-D250](../decisions/gdd-decisions.md)): the beats start with armour and the crosshair only. HEAT appears with JET AND DASH, the scrap count and the radar with SHOOT (the two drones are the radar's first blips), the heavy's line with HEAVY, and the Bandwidth bar and the cast list when the beats end (Dz33 has already shown the powers in the garage). A raid with no training shows everything.
- **No quest cards:** MOVE and JETS AND DASH show no top quest card; Dz33's line and the key pills say what to do. There is no WASD nudge and no separate tip for Netsight.
- **Help:** each beat has one short Dz33 line and one objective line that names the key (the heavy's: HOLD RMB · RELEASE ON RING). A beat that stalls gets help: the line and Dz33 again at 15 s, a plainer line at 30 s, and at 45 s it eases (the drones come lower and closer, the Perfect window widens to the Good one, the box's reach doubles).
- **While the beats run:** no wave is called and no patrol lands; Alert Level time stands still but noise still counts; the band-2 vault stays sealed; the training's State units deal half damage, pay as usual and are not wave units (no pods, no marks); the usual tips for moving, jumping and dashing, firing and the heavy stay quiet.
- **Then** Dz33 sends the pilot on to the rest of First Light (see First Light).
- **Once, and never skipped** ([GDD-D249](../decisions/gdd-decisions.md)): the training is done once the HOLD E beat ends; nothing skips it. A run lost or abandoned before then trains again from MOVE on the next First Light; a later run, after a loss once trained, plays without it. Never on a Sweep and never in co-op (co-op opens only once it is done, see Co-op).


### First Light

First Light is op 1's first mission, the onboarding: whoever plays it (a solo pilot after the training, or a co-op room), the Krew is cleaning up the neighbourhood so the mission can start. It plays on its own small map, a walled-off corner of the Undercity's slums on the market square's street, at tuning 1, in four steps.

1. **Training** (a solo pilot's first run only, see First Light's training).
2. **Scout:** nothing spawns, and the cameras are neither shown nor hittable. After the training, Netsight vision shows no powers and no Trace key, and the strip reads SWITCH ON NETSIGHT. When the pilot turns vision on, Dz33 says "Use Trace to find the cameras!", the Trace key appears and the strip reads TRACE THE CAMERAS. The pilot's Trace lights all four cameras, Dz33 says "Don't hog the bandwidth. Netsight isn't free!" and the strip reads LEAVE NETSIGHT. Nothing spawns while vision stays open. The hunt begins when vision closes, 12 s after the Trace if a partner holds it open, or 60 s after the scout began if the pilot never traces. In co-op, and on any run with no training, the hunt begins at once. The powers show from the hunt on.
3. **The hunt** (begins when Netsight vision closes): the patrol drones, walkers and pods drop in, the cameras show in the world, on the radar and on Netsight, and can be hit. The four cameras stand far apart across the walled block and six State riot drones patrol between them, two groups of three, each group roaming a loop between two cameras. Three patrol walkers pace beats of 14 to 24 m between two points, at half a hunting walker's speed, each 40 m or more from every camera; a walker turns hostile when a pilot comes within 30 m or hits it. A patrol drone hunts the pilot when the pilot comes close or hits it. One hit from any weapon breaks a camera. When the last camera falls, every patrol drone comes for the pilot. The hunt is cleared when all four cameras are down; patrol drones, walkers and snipers still standing then lift off unpaid. While the cameras stand, a pilot who comes within 60 m of the vault is prompted: CHECK THE VAULT · HOLD E AT ITS DOOR, with the vault's street marker and distance (VAULT · n M). A standing camera near the pilot's aim line becomes the aim point (a 2.5 m lock). Each standing camera carries a world marker (no word over it) and an edge arrow off screen. The objective strip reads DESTROY THE CAMERAS, over four pips.
   - **Pods:** when the hunt begins four Overclock pods are laid round the map, and a repair pod drops every 30 s while fewer than three lie on the ground.
   - **Snipers:** once, when two cameras are left, two snipers drop in (three with two or more pilots), each 60 m or more from the zone and from the drop point, roofs preferred. Spooky J says "Watch out for snipers!".
   - **A vault to learn from:** the First Light map holds one band-2 street vault, and the first camera stands 10 to 28 m from its door so the hunt shows what a vault is. It stays shut during the training and can be opened in the hunt (see State vaults). During the scout and the hunt no wave is called, the zone does not fill and the Alert Level's clock stands still; a broken camera lands no patrol and adds no Alert Level noise.
4. **Secure the area:** the waves officially start. The pilot secures the area, the zone outside the Krew garage side, 28 m down the street from where the mech drops, exactly as a Liberation's zone (see Liberation: the zone, the waves, the fill, the pods), but for three waves. Waves 1 and 2 are the two lessons, and wave 3 is the full wave 3 with its ticks and the one Elite. The zone bar has three segments of 20 s (60 s in all). Every mob but a boss and an Elite lands at 75% health; wave 3 fields 75% of its drones, walkers, snipers, ticks and Bulwarks (rounded up, one at least); the Elite is at full strength, health and count. The Alert Level counts time double from the end of wave 2, and its early cap of 2 patrol units lifts when wave 3 lands. The objective line reads SECURE THE AREA, and a zone marker (ZONE · n M, with an arrow) shows once the waves start. LIBERATED comes when wave 3 has ended and the fill is full, with the Extract prompt as in a Liberation.
5. **Hazards are part of the map:** the Undercity's shootable hazard props stand there in First Light like in any Undercity mission from the start; no hazard rule depends on a wave or a phase.

First Light has no State cameras round the zone, no relays, terminal, boss or Uplink node. A wipe loses it as any mission.
### The Uplink raid

An Uplink raid has three steps: **splice the relays**, **hack the Uplink**, then **kill the boss and hold the zone**. It has no waves: the State comes as a steady stream from the drop, answers each splice with a response, and sends its boss at the hack.

- **The Uplink terminal:** every district has one, on the far side of the podium from the insertion, at least 70% of the district's length away. It is the console at the foot of the district's Uplink.
- **From the drop:** the terminal's beacon is lit, locked, and seen from anywhere, the relays show, and a trail of scrap cubes runs from the insertion through the relays, in the order of the shortest whole walk, to the terminal, its cubes shared by each leg's length. Netsight shows the terminal and the route. There is no countdown.
- **The stream:** from the drop until the hack the State never stops coming, the way Risk of Rain 2's director sends its monsters. A director earns credits all the time and spends them on groups of State units that land near the pilots.
  - **Credits:** a second, base × A × N: base is 1.0 at tuning 1 and 0.25 more a step above it (2.0 at tuning 5); A is 1 + the op's Alert Level points ÷ 900, at most 3; N is 1 + 0.5 for each pilot past the first. It starts with 5 credits at tuning 1, 20 from tuning 2, and holds at most 60 at tuning 1, 20 more a step above it, or the dearest unit it can buy if that costs more, × N; credits past that are lost.
  - **Units** (cost, weight, from when): riot drone (10, 4, the drop); Police walker (30, 2; at tuning 1 from the first splice, from tuning 2 from the drop), at most 3 in a group; rooftop sniper (40, 1; from Alert Level 2 or tuning 3), always alone and on a roof perch, at most 1 of the stream's alive; Elite walker (100, 1; from Alert Level 4 or tuning 4), always alone, with the Alert Level's Elite health and damage and no crate, counting as 2 toward the alive cap, at most 1 of the stream's alive. Never a Bulwark or a tick drone.
  - **The pick:** of the units the credits cover whose first unit fits the target pilot's room, any whose cost × 6 is below the credits is too cheap and drops out, unless none would be left; one is drawn, each with odds of its weight × its cost, so the dearest is the likeliest. That unit then lands again and again at once, paying each time, until the credits run short, the group is full (3 at tuning 1, 4 at tunings 2 and 3, 5 at tunings 4 and 5) or the pilot's alive cap is met. Cheap drones come early and in bigger groups; walkers, snipers and Elites take their place as the credits grow.
  - **Timing:** the first try comes 15 s after the drop at tuning 1, 8 s from tuning 2. After a group lands the next try is 6 s later; after a try that lands nothing it is 10 s later at tuning 1, 8 s at tuning 2 and 6 s from tuning 3.
  - **Alive cap,** stream units per pilot: at tuning 1, 2 until the first splice, 3 until the third, 4 after; at tuning 2, 3, 3 and 4; at tunings 3 to 5, 3, 4 and 5; one more from Alert Level 3, never past 5; and always inside the hunter cap (see Alert Level). The stream targets the pilot with the most room, pilot 1 on a tie.
  - **Landing:** one spot 35 to 60 m from the target pilot, within 60° of their way toward their next relay or the terminal and at least 30 m from every mech, just out of their sight when there is such a spot (the group rounds the corner within seconds), else in sight. The group stands on a 4 m ring round the spot, the first unit on the pilot's side.
  - **The opener:** nothing lands at the drop. At tuning 1 the first try lands exactly 2 riot drones 40 to 60 m ahead, in sight of the insertion, holding their fire for 4 s.
  - **Stream units** are never marked, never drop in again near you, move at double speed more than 40 m from their pilot, pay half scrap and drop no pods; like any mob they land lighter early and their kills make noise. On activation the stream stops: its units lift off paying nothing and its credits clear. It comes back as the charge trickle (see Charge).
- **Relays:** every Uplink mission's map lists exactly 3 relays by hand, and all 3 must be spliced: the terminal is locked until then. The 3 are spread over the map so they pull the Krew across it, not round the Uplink; the Undercity's are a slum roof, the overpass and the megablock row. Every relay stands at every tuning. A relay may stand on a street, in a spawn pocket, on a deck or on a roof one jet-jump up from a cell a mech can walk.
  - **Splice:** a living mech within 7 m of a relay in plan and 4 m above or below it, with a clear line from the mech's chest or head to it, holds E for 2.5 s. Letting go or being shoved keeps the progress; two pilots do not stack; a downed pilot cannot splice. A relay can be spliced any time from the drop, in any order. The relays are the team's: a splice stays if its pilot then goes down.
  - **Unbreakable spot:** the floor under each relay and anything over its spot cannot be shot or dropped, like a Sabotage support, so no relay can be cut from range: each one needs its splice ([GDD-D199](../decisions/gdd-decisions.md)).
  - **Splice responses:** each splice brings the State. The first lands its own roster with its ticks, the second wave 3's with the mission's Elite and its crate, the third wave 4's in its three groups (see Waves), 60 to 100 m from the splicing pilot toward the next relay or the terminal; a response's first drop lands 1.75 s after the splice completes. Response units pay full scrap, bring two pods a response, are marked when 2 or fewer are left and drop in again as stragglers, but no counter shows them and nothing waits on them: the hack needs only the 3 splices, so a dash past the fights is legal. At tuning 1, when a response's first unit lands, every unit of the earlier responses more than 40 m from every mech lifts off, paying nothing; the nearer ones fight on but no longer drop in again, and the Elite carrying the crate never lifts off. A response holds the stream off its pilot: from the splice until its last unit has landed, and while any of its units is within 80 m of that pilot (for at most 45 s after its last unit landed), no stream group targets them, and while every pilot is held no credit comes in. At the activation every response group not yet landed is cancelled, every response unit 160 m or more from every mech lifts off, paying nothing, and the nearer ones fight on inside the adds' cap.
  - **The lock:** relays gate only the activation. There is no clock: until all are spliced the terminal refuses the hold, and pressing E there points to the relays left. Until the last splice each relay's beam stands in the sky with its distance on its label, the locked beacon lights one segment per splice, the trail's guide points at the next relay, and the Krew calls each splice's response as it comes in.
  - **Guards:** each relay is a small guard site: 1 riot drone on its post at tuning 1, 2 from tuning 2, plus a Police walker from tuning 3. Starting a splice, being seen within 25 m or firing within 40 m wakes it (+10 Alert Level points, as any guard site). Its first response drone comes about 5 s later, then one every 30 s, at most 1 alive and 2 a mission at tuning 1, 2 alive and 4 a mission from tuning 2, and it stays awake while a splice is held or a mech is within 25 m. Relay guards and their response drones are never marked, pay half scrap with no Perfect double and no Bandwidth, and leave when the Uplink is activated, waking nothing as they go.
- **Activate:** once every relay is spliced, any living mech within 7 m of the terminal in plan and 8 m in height, with a clear line from the mech's chest or head to the console, holds E for 2 s. Letting go or stepping out of reach keeps the progress. On activation the stream stops (see The stream), far response units lift off, relay guards leave, the vault doors seal, and the boss's arrival is staged in beats:
  - a warning and a marker show where the boss will land, a red streak coming down and a ring on the ground: 18 m from the terminal (the Warden, 30 m, with a 16 m ring and 20 m from every mech), on the side away from the pilot who activated it and at least 12 m from every mech;
  - 8 s later it lands on that spot, with an 18-damage stomp within 9 m; its sting, the boss bar and the zone's charge start at the landing;
  - the boss's **adds** (see Waves) land in groups 75 to 110 m around the terminal, and never pile up: at most 6 minor enemies (everything but the boss and the Juggernaut's enraged tick swarm) are alive at once, or 4 at tuning 1 and round the Warden; response units still alive count inside this cap, and the adds' groups wait for room (a Warden's riders, legs and platforms never count); the first group lands 3 s after the Juggernaut, each next group when 2 or fewer are left or 20 s after the last; a pilot alone against the Warden faces at most 1 minor at a time, the first 100 s after it lands, the next when it is down or 45 s later (the charge's trickle on the same clock), and no Alert Level patrol joins that fight ([GDD-D200](../decisions/gdd-decisions.md));
  - the **zone** grows out of the terminal from nothing to a 55 m radius over 8 s;
  - the sky turns from day to night over the next 45 s.
- **Inside the zone:** a mech counts as inside while it is within the zone's radius and within 12 m above or below the floor, or in the air up to 24 m above it.
- **No Alert Level mobs in the boss fight:** from the moment the boss lands, the Alert Level lands no patrols and no extra mobs; only the boss and what it summons are on the field. The Alert Level's points still climb. At the Juggernaut's touch-down Spooky J says once that killing it drops every other bot, and it does: its death takes down every unit it called.
- **Charge:** the zone charges from the moment the boss lands, from 0 to 100%, alongside the boss fight. With every living mech inside it fills in 90 s; with only some inside it fills at that share; with nobody inside it pauses and never drains. Only living mechs count, so a lone survivor charges at full speed. At 100% with the boss alive the HUD says "CHARGED · KILL THE BOSS" and holds; Extract opens only when the charge is 100% and the boss is dead. The **charge trickle**, the stream's return, starts when the adds' last group has landed or the boss dies, whichever comes first, so a pilot who only kites the boss still meets enemies while the zone charges: drones landing 80 to 120 m from the terminal every 8 s, one more per drop for every 20 s since it started, a walker with each drop from 30 s, at most 4 of its own alive and inside the adds' cap. The adds still up fight on.
- **Trickle enemies** are never marked, never drop in again near you, and pay half scrap, as stream units do, so waiting is deadlier, never richer.
- **Extract:** at 100% with the boss dead an Extract prompt runs for 6 s. (In an Uplink raid this changes; see the Planned quiet ending below.) Any living pilot can press Enter to go at once; otherwise the team goes when it runs out. If anyone on the team extracts, the mission is a success for every pilot, down or not, and everyone moves on. A pilot who is down at the extract banks nothing from that mission (no scrap, no crate item: what isn't banked is lost on death) but moves on with the team, in an op taking the Uplink node too ([GDD-D136](../decisions/gdd-decisions.md)). Scrap cubes still on the floor and an untouched salvage crate are lost (the report says how many cubes were left). Leaving a mission early, including quitting the game mid-mission, counts as a death.
- **A quiet ending for an Uplink raid** (**Planned**, [GDD-D265](../decisions/gdd-decisions.md)): once the Uplink boss dies the fight is over and nothing more lands: no stream unit, trickle drop, splice response, pod or Alert Level patrol; units already on the field stay and hunt. The zone ring stays as the arena marker, but nothing charges and there is no CHARGED line. The Alert Level keeps climbing and its tier still shows on the HUD and in the report (+N ALERT), at no further cost in the raid. The Uplink terminal re-arms: HOLD E TO EXTRACT within its reach, no kill count needed, 3 s hold, one holder at a time, and a let-go keeps the progress. Nothing extracts by itself: there is no 6 s prompt or timer, and Enter does nothing. In co-op one pilot's finished hold starts a 5 s countdown (EXTRACTING 5 on every HUD, not cancellable, a pilot may keep looting); at 0 every living mech goes with what it carries, a down pilot moves on and banks nothing, and scrap on the floor and an untouched crate are lost. The vault doors, sealed since the hack, reopen once the boss is down (kr0 2026-12-07): a breach then pays its stash, pod and crate as before but calls no squad. A Liberation, a Strike and First Light keep the charge and the 6 s Extract prompt.

### Alert Level

The State answers every mission, whatever the wave or event. The **Alert Level** is a clock for one op (not heat, which is the mech's), like Risk of Rain 2's difficulty: every op run, a first run, a Sweep or a start over, starts it at 0, it climbs while the op is played, and it is gone when the op ends, taken or lost. It climbs only inside the op's missions: one point a second, two a second late in a mission (a Liberation from its wave 4's end, First Light from its wave 2's end, an Uplink raid from its third splice), and with noise: a drone or tick drone kill 1, a walker 3, a sniper or Bulwark 4, an Elite 6, a broken chunk 1, a dropped span 15, an alerted guard site 10, a torn propaganda board or megacorp ad 2. Unknown stops, the garage, the city map and the pause add nothing, and while First Light's training, scout and hunt run time adds nothing (noise still counts). A Liberation's extract sets the Alert Level back to 0, so the Uplink raid after it starts fresh. There is no high score.

| Level | Points | Patrol every | Units a patrol | Alive at most | Leads with |
| --- | --- | --- | --- | --- | --- |
| 1 | 300 | 40 s | 1 | 2 | a drone |
| 2 | 1,050 | 30 s | 2 | 3 | a walker |
| 3 | 1,800 | 24 s | 2 | 4 | a walker |
| 4 | 2,550 | 18 s | 3 | 5 | an Elite (one alive at a time) |
| 5 | 3,300 | 12 s | 3 | 6 | an Elite |

- **It never stops:** a new level comes every 750 points, with no top. A patrol is at most 3 units; from level 5 each level buys stronger units (Elites), not more of them, and every enemy in the op, waves, the stream, responses, guard sites and patrols, gains +8% health and +6% damage a level past 4. Waves may field a few more mobs as the levels climb. The numbers past level 5 are tuned by play.
- **Lighter mobs early:** every mob but a boss lands with a share of its health set by the Alert Level at its landing: 70% at level 0, 80% at level 1, 90% at level 2, full from level 3 (the growth from level 5 comes on top). A mob keeps the health it landed with as the level climbs.
- **Early cap:** in a Liberation until wave 5 lands, and in First Light until wave 3 lands, the Alert Level holds at most 2 patrol units alive whatever the level; the full level table applies from then. In an Uplink raid the full level table applies from the drop until the boss lands, on top of the stream and the splice responses. The points climb as usual.
- **One cap on hunters:** everything hunting a pilot that is not a wave, a splice response or the boss's adds (Alert Level patrols, vault squads, awake relay guards and their response drones, the stream) is at most 5 per pilot in an Uplink raid until its third splice and 6 from then until the Uplink is activated. A relay's guards still on their posts count toward the cap of every pilot within 60 m of them when anything else would land. What does not fit waits or does not come. In co-op each pilot has their own cap.
- **Patrols** land near the mechs, out of their sight, and hunt them (a broken Liberation State camera's patrol is the exception: it lands 12 to 40 m from the camera, ignores the early cap above, and lands even during First Light's training beats or the Extract prompt). They are not part of any wave (a wave clears without them), are never marked, pay half scrap like the trickle, and stay on the field when the Uplink is activated. Once the boss lands none land (see The Uplink raid, No Alert Level mobs in the boss fight). A patrol unit left 160 m behind every mech lifts off. Nothing lands while the Extract prompt is up.
- **The pressure to leave:** time alone reaches level 1 after 5:00 in the op's missions and each level after it 12:30 later, half that where the clock runs double. Every minute a team lingers makes the rest of the op harder.
- **Expunge records**, a Defector deal (see The campaign), takes 1,000 points off this op's Alert Level, never below 0.
- **Stolen plans**, a Defector deal (see The campaign), add 1,250 points to this op's Alert Level at once. Before the pilot confirms, the card warns of the jump and the level it lands on.
- **Co-op and the climb:** a co-op room plays at the highest Alert Level among the pilots whose own op is the room's op. The Defector's deals stay solo only. The climb is one run with its own fresh clock.
- **On screen:** a panel at the top right, like Risk of Rain 2's, with the scrap count under it, on a gunmetal plate in the State's red. It shows ALERT LEVEL and the level number; an op timer, minutes and seconds with small hundredths, counting the op's mission time only: it runs from each drop, carries from mission to mission (time at an Unknown stop or on the city map adds nothing) and starts over with each run of the op; in co-op it shows the host's, the same on both machines. Under them a striped bar fills toward the next level, and the level names are printed along a strip under it that scrolls steadily with the Alert points under a fixed pointer, as in Risk of Rain 2: the coming name slides in whole and readable as the points rise, and at a level up the new level's name sits under the pointer. A name entering or leaving the strip fades in or out whole, never cut mid-word. Each level has one short name in the State's procedure voice, and the last name holds for every level past the list. An x2 tag shows while the clock counts double. Each level up lands a beat on the panel; from level 5 the plate turns State red and each beat lands harder. The Krew says levels 1, 3 and 5 on the comms card. Points show only as the mission report's gain (+N ALERT) and on the Defector's deal cards; everywhere else the player reads the level.

### State vaults

The State keeps scrap in vaults off the route, each watched by cameras. Vaults are never needed to win: a mission that ignores them plays as before.

- **Where:** the Undercity holds four, spread over the city: one each in bands 2, 3 and 4, 20 to 60 m off the route, and one beside the Uplink area; band 1 has none. Two cameras watch each vault, 12 to 24 m from its door and 8 to 12 m up, with a clear line to it. In a Liberation only the band-2 vault opens; the others stay sealed. The Foundry Belt has no vaults.
- **Breach:** any living mech within 10 m of the door in plan and 7 m in height, with a clear line from the mech's chest or head to the door, holds E for 2.5 s (letting go or stepping out keeps the progress until the doors seal, and a squad landing does not clear it; two pilots do not stack; a plasma-cutter beam held on the door counts as the hold), or a pile-bunker strike, mag-winch hook or Bunker-buster blast lands within 3 m of the door, fired from within 12 m of it with a clear line. A door glows within 40 m. Each vault opens once a mission, and the doors seal when the Uplink is activated.
- **Inside:** every vault pays the same: it sprays 10 scrap cubes, grown by the op tuning's scrap step, picked up into each pilot's own wallet like any cubes (at the Sweep's share on a Sweep), and drops one pod, Field repair or Overclock at the usual odds, landing 6 to 8 m from the door along the spray, on the door's floor, at least 4 m from every mech and in clear sight of the door. One pod a vault, not one a pilot; it is a normal pod (see Pods and the salvage crate). A vault may also hold a salvage crate, 1 time in 6 (see Pods and the salvage crate).
- **The price:** a breach adds 20 Alert Level points plus 10 for each of its cameras still standing, raises the Alert Level's early cap on patrol units (see Alert Level) from 2 to 3 for 60 s, and calls a **response squad**: 2 riot drones plus 1 Police walker per standing camera, landing 35 to 55 m from the breacher out of their sight and hunting them. Squad units are patrol units: never marked, half scrap with no Perfect double. They stay when the Uplink is activated, none lifts off in its first 30 s, and squad walkers keep pace with a walking mech. A squad lands under the hunter cap (see Alert Level): its first drone lands at once while that makes 6 or fewer, the rest wait and land as room frees, and units still waiting are dropped when the Uplink is activated.
- **Cameras:** one hit from any weapon or heavy breaks a camera; it pays nothing and adds 2 Alert Level points. Cameras see nothing else and raise no alarm.
- **The nudge:** at tuning 1 the Krew points out the nearest vault once, after a Liberation's wave 1 ends, if none is open.

### Op tuning

Each mission plays at its op's tuning, a hidden difficulty step from 1 to 5 that no screen shows and nothing a player does changes: every Undercity mission, First Light included, at tuning 1, the Foundry Belt's at tuning 2, the Ministry Core's at 4 and the Glass Quarter's at 5 (see Routes); a Sweep plays its op's tuning, and the climb plays its step. Per step above 1, each value grows by a share of its tuning-1 value (it adds, it does not compound: walker health is 160, 192, 224, 256, 288):

| Grows by | What |
| --- | --- |
| +35% (rounded) | Walker, sniper, Bulwark and Elite counts |
| +20% | Walker, sniper, Bulwark, Elite and boss health |
| +15% (rounded) | Drone and tick drone counts (each capped at 6 a wave) |
| +10% | Drone and tick drone health |
| +8% | Damage every enemy deals |
| +20% | Scrap every enemy drops |

The Juggernaut is eased at the early tunings: its health and scrap are ×0.5 at tuning 1, ×0.75 at tuning 2 and ×0.85 at tunings 3 to 5. In an Uplink raid at tuning 1 every enemy, the boss and its adds included, deals ×0.75 damage.

### Sector conditions and twists

**Sector conditions and twists are off for now:** no mission in any op, Sweep or climb rolls one, and nothing for them shows on the drop splash, the Esc screen or the city map. Their designs wait in the [backlog](backlog.md). Missions have no contracts ([GDD-D236](../decisions/gdd-decisions.md)).

### Death, victory and the climb

- **Armour:** outside an op every mission starts at full armour; inside an op a mech carries its armour from mission to mission, with no floor, and only a Chapel or a Night Bazaar at an Unknown stop repairs it. A mech is destroyed at 0 armour; the mission is lost when every mech is destroyed (unless a solo pilot's Relink spike fires, see Co-op, No revive).
- **On death:** you lose the mission's scrap and any salvage crate item. In an op a lost mission loses the op, which starts over with full armour and a fresh Alert Level (see The campaign, Op rules); on the climb the climb goes back to step 1 on a new seed. Parts, weapon and Netsight upgrades, Netsight unlocks and banked scrap are never lost, and a death puts no wear on parts.
- **Starter mech:** the starter build (minigun, pile-bunker, jump-jets, Reactor Mk1) is free and can't be lost, so a pilot with no scrap can always drop in.
- **Victory:** taking an op's Uplink node completes the op, and its Alert Level is gone. On the climb, extracting step 5 completes it ("CLIMB COMPLETE") and the next climb starts at step 1 with everything kept.
- **Seed:** every mission's seed decides where enemies land, pod timing and the other random draws. Each op's missions are seeded from the save, so quitting never rerolls them. A typed seed (or a seed and tuning step, such as `1234-L2`, typed in the dev console) applies only to a Sweep of a taken op, and to the climb.
- **Your campaign travels with you:** the save code carries your bank, parts, upgrades, Netsight powers, records, collections and op progress, so a campaign can be picked up later or on another machine. It is the only save: no save file is written (kr0, 2026-11-18). Settings are kept on the device.

## Controls and camera

A third-person twin-stick: the legs and the torso are steered separately, so you can retreat while aiming forward.

| Input | Action |
| --- | --- |
| WASD or arrows | Legs, camera-relative: momentum, turn radius, traction |
| Mouse | Torso aim; the torso lags the crosshair and a diamond shows where it really points |
| Left mouse (hold) | Right-arm light gun |
| Right mouse (press, hold, release) | Left-arm heavy weapon: starts the timing ring, release to fire |
| Q | Shoulder active, if one is fitted |
| Shift | Dash in your drive direction, on the ground or once in the air |
| Space | Jump-jet, the vertical boost; one per airtime, back on landing |
| Tab | Turn Netsight vision on or off; in vision the mouse looks around, 1 to 3 pick a Netsight power to place, a click (or the same key) casts it, the right button cancels |
| M | Open or close the Netsight map |
| R | Trace, always available |
| Middle mouse | Ping, the team marker |
| E (hold) | Splice a relay, breach a vault door or hack the Uplink terminal |
| Enter | The main button of an open screen; extract now when the zone is charged (not in an Uplink raid once the quiet ending lands; there the team holds E at the Uplink) |
| Esc | Close the map; otherwise the pause screen (it pauses the mission for everyone, co-op too) |
| H | Hide tips for the rest of the mission |

- **Camera:** a chase camera behind the mech, with four views in Settings: Chase (default), Far chase, Shoulder and Top-down. Walls between the lens and the mech fade out of the way, and the lens never sits inside a building or a big enemy. Taking damage never moves or zooms the camera. Screen shake comes from your own heavy shots, blasts, a walker's charge hitting you, chunks breaking, collapses and pod landings, with hard caps so the screen stays readable.
- **Aiming:** the crosshair follows the first surface under the cursor and snaps to an enemy under it; that snap is how you hit a rooftop sniper.
- **Cover hides:** an enemy behind a wall or a building is hidden, as the eye would see it: no outline, silhouette or tint through cover. Trace (R) and Netsight vision are the exceptions (see Netsight). Edge marks for shooters off screen, the marks on a wave's last enemies and the radar's rings for noise heard (see Interface) are HUD marks and stay.
- **Holding E:** a relay, a vault door and the Uplink terminal each take a hold of E from within their reach (see each), with a clear line from the mech's chest or head, so no hold works through a wall or a deck. With two in reach the hold goes to the one nearest the pilot's aim within 60°, else the nearest, and the prompt names the same one. The E prompt shows on the object whenever it would take the hold (no facing needed), brighter in front of the camera, with a dim ring at twice the reach; progress kept from an earlier hold shows as a part ring.
- **Low armour:** below 35% armour the armour bar turns red and a dark red vignette creeps in from the screen edges.

## Combat

Combat runs on two layers: the right-arm light gun fires in real time, and the left-arm heavy weapon charges on an ATB bar and lands on a timing hit. Movement never stops for either.

### Light weapons

Fire while held. Each shot adds heat. Damage is × power ÷ 100 and × the weapon's upgrade level. Light guns do half damage to armoured enemies (walkers, Bulwarks, the Juggernaut) unless they pierce (rail rifle).

### Heavy weapons and the timing ring

- The heavy weapon's ATB bar fills in 6 s ÷ (power ÷ 100).
- When it is full, press and hold right mouse to start the timing ring. The ring reaches its target 1.0 s after the press. Release to fire; the grade comes from how far the release is from 1.0 s. Still holding at 1.31 s fires as a Miss. You keep driving and aiming while the ring runs.

| Grade | Release after the press | Damage |
| --- | --- | --- |
| Perfect | 1.0 s ± 0.086 s | ×2 |
| Good | 1.0 s ± 0.31 s, outside Perfect | ×1 |
| Miss | earlier than 0.69 s, or still held at 1.31 s | ×0.5 |

- The ring shrinks onto a target ring at the crosshair. The grade stamp and sound land on the release.
- **Pile-bunker by grade:** block damage scales the same way, and it knocks enemies back 19 m on a Perfect, 6 m on a Good, not at all on a Miss. A Miss retracts the pile-bunker and mag-winch for 1.5 s.
- **Mag-winch reel:** the ring shot launches the cable 33 m (41 m on a Perfect), and it latches the first thing in its line of sight for up to 3 s: a drone, tick drone, walker, Elite, Bulwark, sniper or wall. A sniper set back behind a facade is not hooked from the street, and tick drones riding your own mech are never hooked by your own cable. While latched, each press, hold and release of right mouse is one reel pulse that yanks the target 8 m toward the mech at 30 m/s; a wall, walker, Elite or Bulwark yanks the mech 8 m toward it instead. The third pulse reels all the way home: an enemy comes in to 7 m from the mech, and the mech comes in to its stop by the wall, walker, Elite or Bulwark. Pulses take no ring and no ATB. The cable lets go after the third pulse, after 3 s, or when the target dies, and it lets go at once with a drum lock when a pulse finds the pull already at its stop. A Miss launch still latches, with 1 pulse instead of 3. The latch deals 20 damage, graded by the launch, and a Perfect launch stuns the latched enemy for 1.5 s; the stun runs out with time. Bosses are never stunned. A winch stun takes no Tandem bonus, and an enemy cannot be winch-stunned again for 1.5 s after a winch stun ends. An enemy yanked off a perch takes a flat 60 fall damage, credited to the winch pilot. A latch on a tick drone riding a partner knocks every tick drone off that partner, each stunned, and reels only the hooked one.
- The plasma cutter is a held beam on the heavy arm with no ring (see Parts).

### Combo, stagger and Tandem

- **Combo:** ×1 to ×4. Each Perfect raises it by one; a Good holds it; a Miss drops it to ×1, and so does 16 s without a heavy shot. **Standing still drains it twice as fast:** while the mech has moved less than 6 m in the last 3 s, that timer runs in 8 s. Holding the zone usually counts as standing still.
- **Combo reward:** an enemy you kill at ×2, ×3 or ×4 drops 10%, 20% or 30% more scrap, and at ×4 the ATB fills 25% faster. In co-op each pilot has their own combo.
- **Stagger:** a Perfect staggers the enemy it hits for 1 s. A staggered enemy can't move or attack, loses any tell, charge or slam in progress, and takes 50% more damage.
- **Good heavy stun** (**Planned**, [GDD-D264](../decisions/gdd-decisions.md)): a Good heavy that connects staggers the enemy for 0.5 s (0.75 s on a pile-bunker), with the same exclusions as the Perfect's stagger and none on any boss, the Juggernaut included: a Good on a boss only damages. A Good never chains a Tandem, never drops a boss shield, never cancels a winch lock and pays no Bandwidth; a Good on a called unit stuns like any other and pays nothing either way.
- **Tandem (co-op):** a Perfect on an enemy within 1.5 s of your partner's Perfect on the same enemy chains: ×1.5 damage, the stagger lasts 1 s longer, and both pilots gain 5 Bandwidth. One chain per pair of Perfects; the next Perfect starts a new one.

### Damage order

Every hit on an enemy is worked out in this order and rounded once at the end:

1. Base damage of the weapon, shell or blast.
2. × power ÷ 100, and × 1.0, 1.1 or 1.2 for Mk I, II or III (player weapons only).
3. × 1.25 under Overclock.
4. × the grade: 2, 1 or 0.5 for a heavy's Perfect, Good or Miss.
5. **Blocked?** A Bulwark's shield or the Juggernaut's raised shield stops a hit from the front, except a Perfect heavy (and a collapse).
6. × 1.5 for a Tandem chain.
7. × 1.5 into a Bulwark's back.
8. × 1.5 if the enemy is staggered.
9. × 1.25 if the enemy is traced (within 80 m of the pilot's Trace).
10. × 1.5 if the enemy carries a Stolen plans weak point (see The campaign), after Trace, so a Traced hit on it is × 1.9; a hit on it shows a small weak-point tick in the Juggernaut's weak-point yellow. A boss with Stolen plans takes the × 1.5 only while its own weak point is open.
11. × 0.5 for the minigun and shotgun against an armoured enemy (the rail rifle and plasma cutter ignore armour; heavy weapons hit armour fully).
12. The Juggernaut: × 2 with armour ignored while the weak point on its back skull is open, × 0.6 otherwise.
13. × 3 for the flash-vent and mortar against tick drones.

Damage to mechs is the enemy's damage × the op tuning's damage scale (and × 1.25 for an Elite); power, upgrades and grades don't apply.

### Heat

- **The heat meter** runs 0 to 100 and drains 20 a second on a mech with the base heat rating.
- **What adds heat:** minigun 3.2 a shot (11 a second), shotgun 16 a shot, rail rifle 24 a shot, plasma cutter 1 a hit, pile-bunker 28 a shot, mag-winch 28 a launch (none per reel pulse), mortar 18 a volley, dash and jet 10 each, and 5 a second for each latched tick drone. The bunker-buster adds none per shot: its costs are weight, speed, recoil and a slower torso.
- **Heat rating** is the mech stat (base 100) that parts change: a positive change runs hotter, a negative one cooler. Every heat gain is × (1 + (rating − 100) ÷ 200) below 100 and × (1 + (rating − 100) ÷ 100) above it, and the drain is 20 × (1 + (100 − rating) × 0.015) a second, never below 8. So a Cryo-vent heatsink (rating −33) heats about 16% slower and cools about 50% faster.
- **Overheat:** at 100 the mech locks for 3 s: light guns, dash, jets and the heavy weapon stop, a running ring is cancelled as a Miss (nothing fires), and heat falls to 0. The Cryo flash-vent ends a lockout at once.

### Damage to the city

Guns and blasts damage the buildings and pillars they hit. The pile-bunker, bunker-buster, mortar and plasma cutter tear through structures far faster than the light guns.

## Netsight

Netsight is the Krew's hack of the district grid: a holographic overview map, and a vision of the street where the pilot casts powers. It is the pillar "the city is a weapon" in your hands. Every pilot can open either.

- **Open and close:** M toggles the **map**; the camera cuts to the overview at once. The mech does not brace: with the map open it keeps moving (WASD, dash, jet) and takes full damage, and a partner shows a cyan tag that only says they are in Netsight. Weapons are off while the map is open. Tab toggles **vision**: the street view stays and the district draws as the Wire hologram. The map and vision never show together. Time never slows, solo or co-op.
- **Vision:** the mouse looks around as in the street. Pressing 1 to 3 picks that power and turns the reticle into a placement cursor that points at a spot in the pilot's view at any depth, snapped to a 2 m grid, 6 to 90 m from the mech; a left click or the same key again casts it there, the right button cancels, and either gives the look back. Weapons are off in vision: pressing fire or the heavy plays a refusal (the cursor flashes red and shakes, a buzz, and the toast WEAPONS OFFLINE · NETSIGHT ON). Vision draws in six distinct colours (remapped by the colour vision setting) the State cameras' scan paths, cameras, vaults, mobs, crew hazards and pods.
- **The map:** enemies as heat signatures (the icon and its colour say what they are, with no kind word; the boss keeps its name), mechs as icons in their pilot's colour, pods, Pings, every State vault with its cameras and the vaults left, a Liberation's standing State cameras, every relay from the drop, the Uplink and the route. The cursor starts on your mech.
- **Bandwidth:** each pilot's casting meter, 0 to 100. Every pilot starts every mission with 50. It refills 2 a second after 1 s with neither view open. Vision drains 2.5 a second and the map 1 a second (both open: both drains). At 0 both close (toast BANDWIDTH OUT · NETSIGHT OFF) and stay shut until the pilot lets go of both; an empty meter never opens a view. It also fills from your own Perfects (only when the heavy hits an enemy), kills and chunk breaks; overflow is wasted.

| Gain | Bandwidth |
| --- | --- |
| Perfect heavy that hits an enemy | 15 |
| Walker kill | 8 |
| Rooftop sniper or Bulwark kill | 9 |
| Drone kill | 3 |
| Tick drone kill | 2 |
| Chunk break | 3 |
| Juggernaut kill | 40 |
| Tandem chain | 5 each |

- **Powers and Trace:** **Trace (R)** is every pilot's default, not a garage choice and never in a slot; the garage shows it on the left beside the slots, always on. The three choosable **powers** (Blackout, Decoy and Supply) go in slots, picked in the garage; after a pick the garage moves to the next empty slot, and powers in a slot show EQUIPPED. Every pilot starts with two slots holding Blackout and Decoy. **Supply** and a **third slot** are separate unlocks a salvage crate can give; Supply can go in any slot once unlocked.
- **Casting:** a power is cast in vision with 1, 2 or 3 at the cursor. Trace is cast with R at any time, in vision or not. Too little Bandwidth: nothing happens and the card flashes "You need more bandwidth".
- **Upgrades:** each power, and Trace, goes from Mk I to Mk III in the garage for 35 scrap, then 70. Each Mk cuts its Bandwidth cost by 15%. Upgrades are never lost.

| Power | Cost Mk I / II / III | Effect |
| --- | --- | --- |
| Blackout | 40 / 34 / 28 | Cuts the network in a 24 m circle for 10 s. Every enemy inside shuts off where it is: no moving, firing, charging or taking pods. Enemies that walk in shut off for the time left; enemies that drop in shut off for at most 3 s. Shut-off enemies take damage normally. Survivors reboot with a short grace. The Juggernaut shuts off for only 3 s |
| Decoy | 25 / 21 / 18 | A hologram mech. Drones, walkers, Bulwarks and tick drones within 60 m walk to it for 8 s and don't attack. Snipers and the Juggernaut ignore it |
| Supply | 50 / 43 / 35 | Calls a pod down where you point, at least 4 m from every mech. Enemies race for it like any pod |
| Trace (R) | 20 / 17 / 14 | Reveals mobs, State cameras, vaults and pods within 80 m, and enemies within 80 m take 25% more damage. 3 s cooldown |

- **What Trace shows:** the things it reveals show their usual indicators (world marker and edge arrow, radar pips, map icons, vision colours) at full strength for 12 s, then fade over 8 s, and the pilot traces again. Mission objectives (the Uplink, relays, terminal, zone, route, a pod still on its way) never fade, and First Light's cameras do not fade during the hunt.
- A kill on a shut-off enemy pays the normal half scrap, even on a Perfect.
- **In a Convoy** (**Planned**, [GDD-D169](../decisions/gdd-decisions.md)): the map also shows, free, the route with its checkpoints, stops and markers, the truck and its energy, every turret (red, asleep or pink), the energy-cell sites within 120 m of the truck (live cells bright), and each incoming drop or ambush as a red marker and direction arrow 5 s before it lands. Trace also shows every live cell and the next ambush pocket while the reveal lasts. Hacking a turret from the map is a paid map action for 25 Bandwidth, not a power.
- Blackout never affects mechs, pods or the city. Overlapping circles don't stack.

## The mech

A mech is a frame with six slots: Core, Arm-R (light gun), Arm-L (heavy weapon), Shoulder, Legs and Reactor. The frame sets the base stats and every part changes them. A mech gets stronger only by fitting different parts and by upgrading its weapons.

| Stat | Base | What it controls |
| --- | --- | --- |
| Power | 100 | Damage of every weapon and ATB fill speed, as power ÷ 100 |
| Armour | 100 | Max armour, the mech's health |
| Speed | 100 | Top speed, 8 m/s at 100, before weight |
| Weight | 60 | Slows speed and turning by 1 ÷ (1 + 0.004 × (weight − 100)); the starter parts bring it to 100 |
| Heat rating | 100 | How fast the heat meter fills and drains (see Heat) |

- **Size:** the starter mech stands 6.5 m tall. It reaches top speed in about half a second.
- **Movement:** the dash is a 22 m/s burst for 0.4 s (about 9 m), 1.3 s between dashes; it works once in the air. The jump-jet is one vertical boost per airtime. Siege treads have neither.
- **Armour:** one pool; weapons are never disabled. The Nanite repair core restores 2 armour a second after 3 s without damage.

### Parts

The garage sells 22 parts in three rarities. The four starters are free. Every other part is for sale from the start and owned for good once bought. Parts cannot be sold.

| Slot | Part | Rarity · price | Stat change | What it does, and what it costs you |
| --- | --- | --- | --- | --- |
| Arm-R | Minigun (starter) | Common · free | weight +14 | 11 shots a second, 4 damage each. Overheats after about 7 s of fire |
| Arm-R | Shotgun | Rare · 44 | power +10, weight +18, heat +15 | Six 5-damage pellets every 0.55 s, out to about 30 m. Devastating close, weak past it; 16 heat a shot |
| Arm-R | Rail rifle | Epic · 192 | power +15, weight +22, speed −4, heat +15 | A 34-damage slug every 1.1 s out to 126 m, through every enemy in line. Full damage to armour; 24 heat a shot |
| Arm-L | Pile-bunker (starter) | Common · free | weight +14 | ATB melee spike, 45 damage in a short cone; knocks enemies back, and a Perfect knock smashes them through walls. A Perfect kill pays double scrap. 1.5 s retract on a Miss |
| Arm-L | Bunker-buster cannon | Rare · 158 | power +20, weight +34, speed −5, heat +10 | ATB shell: 70 damage and a blast that carves a hole in the city. Recoil shoves you back (not on treads); the torso turns 25% slower |
| Arm-L | Industrial mag-winch | Rare · 96 | weight +16 | ATB cable, 33 m (41 m on a Perfect), 20 damage: reels drones and tick drones in, yanks a sniper off its perch, tears out a pillar on a Perfect. A wall, walker, Elite or Bulwark reels you in instead. It holds up to 3 s and reels in up to 3 right-mouse pulses of 8 m (1 on a Miss), the third reeling all the way home, and a Perfect launch stuns the enemy 1.5 s (see Heavy weapons) |
| Arm-L | Plasma cutter | Rare · 79 | power +5, weight +12, heat +20 | A held cutting beam, no ring: 14 hits a second of 3.2 damage at short range. Ignores armour and cuts through buildings fast. 4 s of beam, then it recharges |
| Shoulder | Cryo-vent heatsink | Rare · 52 | weight +8, heat −33 | Passive cooling |
| Shoulder | Twin-pod siege mortar | Epic · 175 | power +5, weight +24, speed −4 | Q lobs two shells onto the cursor, 16 to 57 m away, every 7 s: 30 damage at the centre, 15 at the edge of a 7 m splash, and a hole in the city. 18 heat |
| Shoulder | Cryo flash-vent | Rare · 70 | weight +10, heat −15 | Q dumps all heat, even in a lockout, and slows enemies within 16 m to 40% for 3 s (8 damage). 10 s recharge |
| Shoulder | Uplink antenna | Rare · 96 | weight +6 | Your Bandwidth gains and refill are 50% bigger and your Netsight powers and Trace cost 20% less. No active |
| Legs | Jump-jets (starter) | Common · free | weight +8 | Shift dashes (10 heat), Space jets |
| Legs | Strider servo-legs | Rare · 88 | armour −10, speed +14, weight +2 | The dash recharges almost twice as fast and costs half the heat |
| Legs | Siege treads | Rare · 122 | armour +25, speed −8, weight +38 | Immune to recoil and walker shoves. No dash or jet; turns at half speed |
| Core | Composite frame | Common · 26 | armour −15, speed +10, weight −12 | Lighter and faster, with less armour |
| Core | Ablative slag-plating | Rare · 140 | armour +60, speed −20, weight +40 | Much tougher, about 30% slower |
| Core | Nanite repair core | Epic · 166 | weight +10, heat +8 | After 3 s without damage, repairs 2 armour a second |
| Reactor | Reactor Mk1 (starter) | Common · free | weight +4 | The standard reactor |
| Reactor | Reactor Mk2 | Rare · 105 | power +15, speed +6, weight +8, heat +10 | More power and a faster ATB; runs hotter |
| Reactor | Reactor Mk3 | Epic · 210 | power +30, speed +12, weight +14, heat +22 | Top power and speed; heavy and hot |
| Reactor | Cold-fusion cell | Epic · 245 | power +20, speed +6, weight +10, heat −12 | Nearly Mk3 power that runs cool. The most expensive part |

Every part is designed to pass six checks: one verb it adds to play, a cost you feel, visible on the mech, a place in one of five synergy lanes (Heat, Timing, City, Swarm, Netsight), a rarity that paces it, and a source (the garage or a salvage crate).

### Weapon upgrades

Every weapon (the light guns, the heavy weapons, the mortar and the flash-vent) can be upgraded twice, Mk I to Mk III. Each Mk adds 10% damage to enemies (Mk II 110%, Mk III 120%); heat, rate of fire, range and damage to the city don't change. The Mk belongs to the owned part, survives swapping and death, and starter weapons can be upgraded too.

| Rarity | Mk I → II | Mk II → III |
| --- | --- | --- |
| Common | 35 | 70 |
| Rare | 61 | 122 |
| Epic | 105 | 210 |

### Wear and repair

- On extract, each fitted part that is not a starter gains wear equal to 10% of the damage the mech took in the mission ÷ its max armour, up to 100%.
- Wear cuts every stat change that helps you by that percentage; costs and upgrade levels stay as they are.
- Repair restores a part fully for its price × its wear × 25% (common), 50% (rare) or 75% (epic), rounded up. The garage's one Repair button repairs fitted parts in slot order and skips any the bank can't cover. Starters never wear.

## Garage

The garage is the only place your build changes: the Krew's garage, one bay, your mech standing large with the selected part on it before you buy. Dao works his counter in the background art; parts are bought from Spooky J's list.

- **Spooky J (Parts):** the mech's slots on the left (the frame and the six slots, each showing its fitted part, Mk and wear), and on the right the mech's stats (Armour, Speed and Heat bars, Power and Weight chips, showing the change of the selected part) above the parts list for the selected slot: the parts you own and every part for sale that fits it, an unowned one with its garage price. One button says what it does: FIT, FITTED, BUY · n (NEED n MORE when short) or LOCKED, with UPGRADE · n and REPAIR · n under it. **Buying** pays the full price from the bank and fits the part in one press; it is owned for good. Swapping back to an owned part is free. Core and Shoulder can be left empty. A part a crate gave is marked "New". Buying and fitting follow the refit rule: only between ops and before an op's first mission. Parts cannot be sold. In co-op each pilot buys from their own bank.
- **Netsight powers:** shows Trace on the left beside the slots, always on, and Blackout, Decoy and Supply with their Mk and cost, puts a pick in the next empty slot (EQUIPPED shows on a power in a slot), upgrades them, and says a salvage crate can unlock what is locked.
- **TO METR0NIKS**, the big button, opens the city map in solo, where the op's missions start (START or RESUME, then the drop splash). When the op waits at an Unknown stop it keeps its old route: DROP IN when a mission is next, REST STOP back to the stop. In co-op it reads BACK TO LOBBY, where both pilots ready up.

### Collection

Each pilot keeps a collection of the propaganda posters they have torn down, the monsters they have killed, and the vows and chapels they have seen. It travels with their save code, is their own in co-op, and starts empty with a new campaign. The **Collection** screen opens from the title (and from a garage button, **Planned**, [GDD-D140](../decisions/gdd-decisions.md)) and has three tabs; whatever the last mission added wears a NEW sticker until the screen has been seen.

- **Posters:** propaganda comes in 14 cuts, 8 State and 6 megacorp ads. The State's 8: a brick-and-hands, an eye-crowd, a feeds-all, a gear-heart, a labor-tower, a many-hands, an officer-and-drones, and the eye-truss plaza screen. The megacorps' 6 ads are an exec-smile, a grin, a helper-bot, a holo-doctor, a pill-pack and an umbrella-family. Tearing down a board that shows a cut the pilot has not collected is a **new poster**: it pays 10 scrap in all (see Economy). The cut joins the collection the moment the board comes down, and an ADDED TO COLLECTION card shows its art and the count; the cut stays collected even if the pilot then dies, the mission is lost or the pilot quits. In co-op the pilot whose shot, heavy or collapse tore the board gets the cut; for a collapse, the pilot whose hit last damaged the chunk takes every cut on it. A collected cut shows its art with the State's lettering cropped away; an uncollected one is a silhouette with "?". The tab shows the cuts in two captioned sections, STATE and MEGACORP, and counts "n of 14". At most 14 new posters a campaign, so it rewards exploring and is no farm.
- **Monsters:** seven monsters can be discovered: the Riot drone, Police walker, Rooftop sniper, Tick drone, Bulwark (not in Hardlight yet, no model), Juggernaut and the Warden. A monster is discovered when the pilot kills one: the last pilot to damage a unit gets the credit, as for its scrap, so a partner's earlier hit does not count, and a unit no pilot damaged credits no one. The Juggernaut and the Warden count when killed (the Warden in the Foundry Belt's Uplink); a Warden's leg or platform never counts, and its rider Sniper counts as a Sniper. The monster joins the pilot's bestiary at the kill, as a poster joins at the tear, and stays through a death, a lost mission or a quit; in co-op each pilot has their own bestiary. Monsters carry no bonus: discovery pays nothing. An "ADDED TO BESTIARY" card shows at the kill, with the monster's art, its name and the count. A discovered monster shows its art, its name and one line of its lore; an undiscovered one shows "???" and "Defeat one to file it.". The first time a pilot acquires Stolen plans for a monster, its page gains that monster's weak-point lore and the Stolen plans, kept for good even if the op is lost.
- **Vows:** every vow a Chapel shows the pilot, taken or not, and every chapel art the pilot sees joins the collection the moment it is shown; a Chapel is between missions, so there is nothing to bank or lose. A seen vow shows its name, its kind (buff, price or mix) and its exact text; an unseen one is a "?" card. The chapel arts seen show above them: one card today, whichever chapel the Chapel showed. **Planned:** each of the three chapels (the furnace chapel, the overpass shrine and the rooftop glasshouse) is its own card, and each new chapel art a district adds is a new card ([GDD-D144](../decisions/gdd-decisions.md)).

## Pods and the salvage crate

Pods are one-use boosts that land during a wave, and every pod is a race.

- Each wave (in an Uplink raid, each splice response) drops two pods at random times 1.5 to 6 s into it, on open ground 40 to 85 m ahead (in First Light and a Liberation 15 to 40 m from the zone's centre), at least 4 m from every mech. A marker and a 3 s countdown show where each lands. First Light's training drops none.
- A mech that touches a pod takes it, except a Field repair pod at full armour: it waits on the floor and the pilot is told "Armour is full: the repair pod waits for you" (a Convoy pod that would still mend a hurt truck is taken). A pod is a drum with a dome cap, green for Field repair and orange for Overclock; POD INBOUND shows when one is called, it drops from 30 m in the marker's last 0.8 s and lands with a dust ring and a thud, and its tag says what it gives in its colour (FIELD REPAIR +40%, OVERCLOCK 15 S). Drones below half health go for pods, and an armoured enemy that walks over one takes it too (a walker that takes Field repair heals). A toast says when an enemy takes one.
- A State vault drops one more pod when it opens. Pods not yet dropped when a wave clears never drop. Pods on the floor despawn when the Extract prompt opens.

| Pod | Odds | Effect |
| --- | --- | --- |
| Field repair | 70% | Restores 40% of the taker's max armour |
| Overclock | 30% | For 15 s the taker attacks 1.5 times as fast (light gun and ATB), deals 25% more damage and builds heat 1.5 times as fast; the frame also moves 20% faster for the first 2 s flat, then that bonus fades away evenly over the rest of the buff (its full length, whatever it is) until the frame is back to normal speed. A drone that takes it fires twice as fast; a walker gains nothing |

**Salvage crate:** the mission's first Elite carries one on its back and drops it where it dies. A pilot who touches it gets one random thing they don't have yet: a part (free, not fitted), Supply, or the third Netsight slot, each equally likely. The item is kept if its pilot extracts and lost on a death, including being down when the team extracts ([GDD-D136](../decisions/gdd-decisions.md)). Enemies can't take it. Only one crate item per climb: once one is extracted, the rest of that climb has no crate. A pilot who already has everything gets none.

**A vault's crate:** every State vault (see State vaults) holds a salvage crate 1 time in 6, only while a living pilot can still take an item and has no crate item this mission; a Sweep never gets one. A pilot already carrying a crate item cannot take a second, so a co-op team may bank two items in one mission, one each.

## Economy

Scrap is the only currency. One cube is one scrap, and cubes must be picked up: they fly to a mech within 19 m. Each pilot keeps their own mission wallet from the cubes they pick up.

| Source | Cubes |
| --- | --- |
| Riot drone | 3 to 5 |
| Tick drone | 2 to 3 |
| Rooftop sniper | 6 to 8 |
| Police walker | 8 to 10 |
| Bulwark | 10 to 12 |
| Elite | A walker's cubes (the 1.5 is applied in the payout) |
| Juggernaut | 18 to 22, × 2 and × its tuning ease |
| Collapse landing | 2 to 4 for a big piece |
| State vault | 10 + 20% a tuning step, and one pod |
| LIBERATED | 30 × the op tuning's scrap scale, to every living pilot, once a run of the op (see First Light and Liberation) |

**Dao pays for propaganda.** Every propaganda board in a district, State or megacorp ad, is a target: paste-up posters, banner and plate fields, wall, rooftop and pole billboards and the plaza screen. One hit from any weapon or heavy, a mortar shell's splash included, tears a board down, and a board also comes down with the chunk it hangs on, credited to the pilot whose damage broke that chunk. Dao pays the pilot who tore it 1 scrap into mission scrap (lost on a death, banked on an extract), at most 20 per pilot per mission; past the cap a board still counts but pays nothing. A **new poster**, a cut the pilot has not collected yet (see Collection), pays 10 in all, once per cut: the board's 1 plus 9 more when the mission is banked (past the cap only the 9). The 9 is paid at the Sweep share (60%) when the mission's scrap is: a Sweep, a replayed step, or a mission outside the pilot's own op step. The cut is collected at the tear, but the 9 is scrap and banks only on an extract: when the pilot dies or the mission is lost, the 9 is owed, and the next extract on which the pilot tears that cut again pays it. Each pilot also keeps an all-time **Torn** count, carried by the save code and shown on the mission report; it is a count only and unlocks nothing, the Poster collection is the unlock. A torn ad pays, counts toward Torn and joins the Poster collection like a State board, and adds to the Alert Level like one.

**Kill payout:** a normal kill pays half its cubes; a kill by a Perfect heavy pays double, so a Perfect kill is worth four normal kills. The combo (+10% a step) and a collapse kill (+15%) add together, then everything multiplies: cubes × payout × Elite (1.5) × tuning scale × condition × (1 + combo and collapse bonus) × ½ for stream and trickle enemies, rounded once. Example: a tuning-3 walker that rolls 9 cubes, killed by a Perfect at a ×3 combo: 9 × 2 × 1.4 × 1.2 = 30 scrap. The Juggernaut's cubes are doubled and then eased like its health (×0.5 at tuning 1).

| Sink | Cost | Repeatable |
| --- | --- | --- |
| Buy a part | 26 to 245 | No |
| Upgrade a weapon | 35 to 210 a Mk | Twice per weapon |
| Upgrade a Netsight power or Trace | 35, then 70 | Twice each |
| Repair a worn part | price × wear × 25 to 75% | Yes |

Income is kept low so that buying a part stays earned; upgrades and repairs keep scrap useful once every part is owned. Every part together costs about 2,100 scrap.

**Pacing targets** (what tuning aims for): a mission lasts 6 to 9 minutes and a winning climb 30 to 45; a tuning-1 extract banks about 60 to 100 scrap per pilot, so the first bought part comes after one or two missions and a full garage takes about four to six climbs; solo extracts about 90% of tuning-1 missions falling to about 30% at tuning 5, co-op about 95% falling to about 50%.

## Enemies

Security units of the State. They drop in from the sky, wear State red on dark gunmetal, and read by silhouette and red lamps.

| Enemy | Health (tuning 1) | Behaviour |
| --- | --- | --- |
| Riot drone | 60 | The basic flier. Hovers at 8 m, sees about 60 m and engages within about 40 m: holds still for a 0.45 s tell, then fires a 7-damage orb every 1.7 s (the orb slows and weakens as it flies, to 40% at 80 m, where it fades out; [GDD-D248](../decisions/gdd-decisions.md)), strafes and holds its range. From tuning 3 it fires a burst of two: the second orb gets its own 0.45 s tell 0.6 s after the first and leaves about 1.05 s after it; losing sight mid-burst drops the second orb. Fights as a squad (below) |
| Police walker | 160, armoured | A hunched four-legged walker. Closes to about 14 m, tells for 0.5 s, then charges in a straight line for 1.8 s: 22 damage and a big shove, plowing through barriers and walls. 0.8 s to recover, 1.1 s before it charges again. Doesn't shoot; sprints and stomps, and hunts as a pack (below) |
| Elite | 320 (double a walker's) | The Riot Captain: the walkers' officer, an armoured torso on a four-legged ram base, bigger than a walker, with 40% more damage and 1.5 times the scrap. It charges again after half a walker's wait, and carries a riot gun and a shock spear (its kit below). Wave 3 and the second splice's response always have one, and so does wave 5; the first Elite carries the salvage crate |
| Rooftop sniper | 110 | Perches on roof edges and hops to a new perch every 7 to 10 s. Its laser paints your mech's body for 1.5 s and locks for the last 0.5 s, then fires for 20 every 4 s (every 3.2 s from tuning 3): it hits only a mech whose body is still within 1.8 m of the locked point, so a sidestep, dash or jump at the lock dodges it, and a wall blocks it. Knock it off its perch (fall damage and a 2 s stun) or catch it on the street |
| Tick drone | 18 | Small crawlers in packs that run straight at a mech, climbing walls at half speed when their way is blocked. A tick latches on within 4 m, adds 5 heat a second and detonates after 3 s for 10 damage. A dash flings latched ticks off; any heavy smashes them; the flash-vent and mortar hit them three times as hard |
| Bulwark | 220, armoured | A slow walker behind a riot shield that blocks every hit within 60° of its front. Bashes at close range for 15 and a big shove. A Perfect heavy or a collapse breaks the shield for 5 s; hits into its back do 50% more. Slow to turn, so one pilot holds it while the other flanks. Not in Hardlight yet: it has no model, so it does not appear until one is made |

- **Armoured** enemies take half damage from the minigun and shotgun; the rail rifle and plasma cutter ignore armour.
- **Decoy** draws drones, walkers, Bulwarks and tick drones; snipers and the Juggernaut ignore it.
- **Catch-up:** a stream, trickle or Alert Level drone or walker (never a wave or response unit) more than 40 m from the pilot it hunts moves at double speed, so a team that walks on still meets them.

### Camping

A pilot who stays put gets punished. A pilot who has stayed within 14 m of where they stand now for the last 5 s is **camping** until they leave that circle (10 s inside the charging zone); a dash-hop inside the circle does not reset the count. Neither the Netsight map nor a Decoy pauses the count. The Convoy truck never camps. A camping pilot's drone squad spreads all the way round them, with one drone behind their aim, every Police walker that sees them sprints at them, and the Juggernaut hurls at them sooner and from closer (see The Juggernaut).

### The drone squad

The riot drones hunting a mech fight as its squad. Their orb damage, speed and fire rate are as above, so a pilot who keeps moving meets about what a lone drone gives.

- **Spread:** they take places spread across about 200° round the mech at their firing range, so orbs come from different sides.
- **Spacing:** no two wind-ups at one mech start closer than 0.2 s apart, so orbs come as a beat from different sides, never one salvo that a single dodge clears. A far or hidden drone never holds up the rest. A tuning-3 burst's second orb waits its turn the same way; a burst drone that falls more than 1.2 times its range behind drops the burst and waits its full fire time.
- **Cover:** a drone that is hit (being aimed at is not enough) ducks behind the nearest wall or roof that blocks the pilot's sight, looking up to 10 m to its sides and back, waits 1 to 1.6 s, then pops out at a new spot in sight and fires. Cover and peek last at most 3 s, then it hunts as usual; it hides at most once every 4 s, counted from the end of its peek. No more than a third of a squad hides at once, rounded down, so a squad of 1 or 2 never hides. No drone hides from a camping pilot, and a marked drone (the last few of a wave, and every drone the Juggernaut calls), one drawn by a Decoy or one going for a pod never hides.

### The Police walker's sprint and stomp

The walker's walk is unchanged; two moves close the gap and punish hugging its flank.

- **Sprint:** when it sees its mech 20 to 40 m away (a camping mech at any distance in sight beyond its charge range), it stops and paws the ground for a 0.7 s tell, its red back strip flaring, then runs at 5.8 m/s (a mech walks at 8) for up to 4.6 s, turning slowly, so a sidestep or a dash makes it overshoot. The sprint does no damage itself; once inside its charge range it goes straight into its 0.5 s charge tell. It waits 7 s before it sprints again (4.5 s for an Elite), counted from the tell and again from the end of the move, so a sprint cut short by a stagger, a Blackout or a Decoy still waits.
- **Stomp:** while its charge is cooling down, a mech on the ground within 7.5 m and outside its front 90° (beside or behind it, where the charge cannot reach) makes it rear up for a 0.6 s tell with a red ring of the full reach, then stamp: a shockwave out to 7.5 m for 14 damage to mechs on the ground. A jump or a dash clears it, and so does standing 4 m or more above or below the walker. It waits 5 s before it stomps again, counted as the sprint's wait is. A ready charge stays its answer to a mech beside it.
- A Decoy beats both.

### The walker pack

The Police walkers of a wave or a splice response (Elites too, never the Bulwark) hunting the same mech are its **pack**, like wolves. Their speeds, ram, sprint and stomp are as above; stream, trickle and Alert Level walkers fight alone.

- **Lead and flanks:** the walker nearest the mech leads and fights as usual. Every other walker within about 40 m of the mech walks to a place 16 m from it, the first 75° to one side of the line from the lead to the mech, the second 75° to the other side, the third straight behind, so the pack closes from the front and both sides. A flanker that reaches its place, or has tried for 4 s, then fights as the lead does. If the lead falls, the nearest walker leads.
- **Rams in turns:** no two ram tells at one mech start closer than 0.8 s apart, so the pack hits in a beat the pilot can read, never one wall of rams.
- **No standing under a roof:** a mech that has stood 4 m or more above a walker's floor for 1 s (on a roof, a ledge or a span, out of ram reach) makes its pack **lurk** while at least two walkers hunt it: each walker looks for a spot on its own floor within 12 m where the mech cannot see it and waits there; with none, it backs off straight away until it is 28 m off or out of sight, and holds there until the mech moves 6 m. Lurkers neither shoot nor ram nor walk back into the open. A lurker the mech has seen for 8 s in all gives up and hunts, and does not lurk again for 6 s. When the mech comes back within 4 m of their floor for 0.5 s, every lurker in sight sprints at it at once (its usual 0.7 s tell, its sprint wait set aside for this rush).
- **Calling it in:** a mech that stays up out of reach for 10 s with a lurking pack has the pack call two riot drones onto it, landing 20 to 30 m from the mech, then again every 15 s while it stays up, at most two called by one pack alive and at most two calls a pack in a wave ([GDD-D155](../decisions/gdd-decisions.md)). Called drones pay nothing (no scrap, Bandwidth, kill stats, Perfect or Tandem pay), as the Juggernaut's do, so the call is no farm.
- The last walker of a wave never lurks, so a wave can always be finished from where the pilot stands; camping (above) still applies on top, and a Decoy beats every part.

### The Riot Captain's kit

Every Elite keeps its double charge and carries a riot gun on its right forearm and a police shock spear in its left hand, with three powers. In order of priority:

- **Riot surge** (once a life, from tuning 2): at half health or less, with a mech within 12 m, it plants the spear. A red ring shrinks over 1.2 s and draws every mech within 12 m toward it at 4 m/s (a dashing mech is not drawn, one on siege treads at half the pull; walking away still works against it). Then it slams: 26 damage at its centre falling to 8 at 8 m, nothing past 8 m, and a 4 m shove outward (siege treads take the damage, not the shove). While it surges it cannot be staggered and takes 60% damage. A Blackout cancels it before the slam, and it may surge again 10 s later.
- **Riot lock:** after a hit leaves it at 80% health or less, it stops for a 0.6 s tell (plates lock with a white-gold flash), then for 3 s takes 65% damage and cannot be staggered or knocked back, while it keeps walking, charging and shooting. A Perfect heavy in the tell cancels it (10 s before the next); a Blackout ends it; 14 s before the next, counted from the lock's end.
- **The charge**, as a walker's; while it tells and charges it spins the spear in front, so gun and impact hits from within 45° of its front do half. Heavies do full, and a Perfect still stops it.
- **Spear throw:** at a mech 15 to 30 m away in sight, every 8 s (the first 4 s after it lands, 3 s later for each other Elite alive): a 0.6 s wind-up with a red aim line that tracks, leading the mech, and locks for the last 0.2 s, then a spear at 40 m/s that hits the first mech in its path for 14 and a walker's shove; a shove that ends on a wall does 8 more, and that mech is not shoved by a spear again for 1.5 s. A dash at the lock dodges it, a wall stops it, and a Decoy draws it.
- **Riot gun:** at a mech 12 to 30 m away in sight, a 1.8 s burst of 6 dodgeable red bolts (4 at tuning 1), 3 damage each at 20 m/s, aimed where the mech is; then it overheats and vents for 2.4 s, the window to punish it. It does not fire while it tells, charges, recovers, throws, locks or surges, while a Decoy draws it, or for 1 s after its spear hits.
- Only one Elite at a time winds up a spear or surges. Every damage above grows with the op tuning and the Elite's 40%, like every enemy's. Nothing in the kit is random.

### The Juggernaut, the Uplink boss

The State's answer when the Krew hacks an Uplink: a boss walker far bigger than any Krew mech, moving on its knuckles like a gorilla, with two equal heavy arms ending in claws that fold into a shield, and a skull on its upper back where its weak point shows. It lands by the terminal 8 s after the Uplink is activated, at every tuning.

- **Health:** 900 × the op tuning's growth × its ease: 450 at tuning 1, 810, 1,071, 1,224 and 1,377 at tuning 5. It takes only 60% of a hit's damage outside its weak-point windows, and light guns do half against its armour. Shoves and knockback don't move it.
- **Phases:** it changes at two thirds and one third of its health.
- **Movement:** walks at 6 m/s and gallops at 8.1 m/s when every mech is over 30 m away, but never faster than 8.4 m/s nor than the nearest mech's own top speed: a careful pilot on foot is never run down, only a mistake gets caught.
- **Charge:** within 30 m it tells for 0.9 s, then charges for 1.8 s at 13.8 m/s, plowing through buildings and pillars: 28 damage and a big shove, then 0.7 s to recover. From the second phase a charge chains straight into the ground smash. A Perfect stagger stops it.
- **Shield block:** 6 s after it lands and then every 12 s, its arms fold into a shield (0.5 s tell) for 3 s. Hits into its front 120° do nothing; sides and back hit as usual. Every second block is a **ricochet** block (the plates glow red): each gun shot it stops sprays back as three dodgeable red bolts in a 25° fan that share half the shot's damage (at most 24 bolts alive; they hit the first mech in their path, a partner included). A Perfect heavy into the shield staggers it and drops the block.
- **Reflected bolts hurt mobs** (**Planned**, [GDD-D263](../decisions/gdd-decisions.md)): a red ricochet bolt also hits the first non-boss enemy it flies through (a drone, tick drone, walker, sniper, Elite or Bulwark, the boss's own summons included) for its own damage, then it stops; it still hits a mech that is in its path first. A kill it makes pays scrap and Bandwidth to the pilot whose shot was reflected, as a gun kill, except a called unit, which pays nothing. At most 2 mob kills a block credit, so stand so its drones are in the line, but a point-blank shotgun cannot clear a room in one block.
- **Back skull:** when a block ends (1.5 s), after a ground smash (1.8 s) and after a pillar slam (3 s), its weak point opens on the skull on its upper back: hits there do double damage with armour ignored.
- **Pillar slam (from the second phase):** every 8 s it tells for 1.3 s, then tears out a pillar pair, with a stomp of 18 damage within 9 m. Its weak points then open for 3 s.
- **Ground smash:** when no pillar is in its slam reach and a mech on the ground is 8 to 22 m away, every 10 s (8 s from the second phase, first at 6 s after landing) it rears up for 1.1 s with both fists overhead and a red ring 8 m ahead toward the mech (tracking, locked for the last 0.35 s), then smashes: 24 damage within 5 m, and a shockwave ring out to 14 m for 12 to mechs on the ground (a jump clears it). Props within 6 m break. With a pillar in reach (second phase on) it prefers the pillar slam.
- **Grab and throw:** 4 s after it lands and every 7 s after, it snatches whatever it can lift out of the air or off its floor (0.9 s): a riot drone, or a police walker within 16 m, the nearest first. Never the Riot Captain, a Bulwark, a sniper, a tick drone or a boss, nor a walker that is dropping in, shut off, knocked down, climbing or on a mag-winch, nor a garrison guard at its post. It holds the unit overhead for 1.3 s with a red ring on the ground at a mech 12 to 48 m away, then throws it: 26 damage within 3 m, 14 within 7 m, to mechs only. A held unit takes double damage and is hit as big as it is drawn; shooting it dead, any heavy hit on it, a Perfect stagger or a Blackout breaks the grip. A thrown drone or walker pays nothing and a thrown walker leaves the wave, freeing its place under the adds' cap. A held unit shot dead pays like a shut-off one (the normal half, even on a Perfect heavy). When the grip breaks the unit falls and fights on; a walker let go lands like a drop-in, hitting a mech under it for 10 times the op tuning's damage, and one let go over a roof falls at the nearest spot on the Juggernaut's floor instead.
- **Rubble hurl:** when a mech in sight is 30 to 70 m away, it rips a slab off the street and holds it overhead for a 1.2 s tell with a red ring on that mech (the farthest such mech); the ring sits on the mech and follows it until the last 0.35 s, then locks, so it punishes standing, not walking. Then it throws: the same burst as a thrown drone. The first comes 5 s after it lands, then every 7 s (5 s enraged). It needs no drone and ignores a Decoy; a stagger or a Blackout cancels it.
- **Calls drones:** from the first phase it roars for 1 s and two riot drones land 20 to 30 m round it, every 16 s (11 s enraged), at most 4 of its drones alive. They are throw ammo and fall with it, but pay no scrap, no Bandwidth and no Perfect or Tandem pay, and count for no kill stats. They are marked, so they hunt as plain drones and never fight as a squad or take cover.
- **Shoulder bash:** a mech that hugs it gets thrown off. While any living mech stands within 9 m of its centre, a closeness count climbs; farther off it falls twice as fast, and it holds while its weak points are open, so standing close in an opening is the reward, not the mistake. When the count reaches 2 s it drops its shoulder for a 0.7 s tell with a red ring of 9.5 m round its feet, then bashes: every mech inside the ring, up to 8 m above it, takes 16 damage and is shoved straight out 16 m in 0.35 s. Dashing out of the ring during the tell is the answer; a jet hop late in the tell is still hit, a full jet burn pressed at the very start of the tell clears it, and only a mech on a roof is out of reach. A mech on siege treads takes the damage and stays. The bash replaces a spear shove still to land on that mech, so no spear wall hit follows. A stagger or a Blackout cancels the tell. It waits 6 s (4 s enraged) before the next, counted from the tell, and the count starts again from 0. It bashes only from its walk, never in the middle of a charge, smash, hurl, grab or call.
- **Against a camper:** a camping mech is its first hurl target from 12 m out; its ground smash waits run twice as fast while the mech nearest to it camps, and its hurl wait while a camping mech is 12 to 70 m away, never because a partner camps far off.
- **Enraged (last third):** it moves 25% faster, charges and blocks more often, and roars to call in tick drone packs every 15 s; like its called drones, they pay nothing.
- **Blackout** shuts it off for only 3 s. Killing it gives 40 Bandwidth, a big scrap drop, the drones and tick drones it called die with it, and the zone starts to charge.

### The Warden, the Foundry Belt's Uplink boss

A slow, huge, many-target fight, the opposite of the Juggernaut's close charge: you strip its riders, break its legs and dodge its barrage. A wide red crab hull with an eye cluster and teeth at the front, four spiked legs, two claw arms under the front, a row of stacks on top (its mortar tubes) and two rider platforms. It stands about 22 m to the stack tops, its hull 26 by 18 m with the belly 8 m up so a mech can walk under it, on a 32 by 24 m footprint. It lands 30 m from the terminal, on the side away from the pilot who activated it, 8 s after activation, with an 18-damage stomp within 16 m. It walks at 1.5 m/s, turns 25 degrees a second and stays inside the Uplink's clear disc; a planted foot breaks props within 2.5 m. Its adds are capped at 4 alive; its riders, legs and tick packs never count. No Juggernaut and no extra rooftop snipers wait at this Uplink: the two riders are its sniper team.

- **Health (tuning 2):** hull 2,700; each of 4 legs 918; each rider platform 405. The hull is armoured (light guns do half). Legs and platforms take full damage and ignore armour and the riders' cover. While any rider rides, the hull takes half damage.
- **Riders:** two rooftop snipers on platforms at the front corners. They fire in turn at least 1.5 s apart with the sniper's body lock and cannot see a mech under the hull. Killing a rider or breaking its platform drops it to the street (60 damage, 2 s stun), where it fights on as a sniper.
- **Weak point:** the eye cluster takes double damage with armour ignored while the Warden is staggered, and for good once it has collapsed.
- **Barrage:** every 9 s (7 s below half health) it fires 4 shells from its stacks at the nearest mech 18 to 70 m away: a line along its aim, 6 m apart, centred where the mech stood at the call, with rings on the ground 2.0 s before impact, landing 0.15 s apart. Each does 20 within 4 m to mechs and 40 to enemies, and chips the city as a mortar does.
- **Claws:** a grounded mech 4 to 12 m beyond the hull's front edge and within 50 degrees of its heading gets a 0.8 s tell (claws open, a red arc on the ground), then 18 damage and a big shove, every 5 s.
- **Below half health:** a stomp at a grounded mech within 13 m of its centre (under the hull): a 1.0 s tell with a ring under the hull, 25 damage within 13 m, every 6 s. A tick pack hatches from its belly every 15 s (a 1.0 s tell; 4 ticks, more with the op tuning, at most 6), and dies with it.
- **Legs:** breaking one staggers it for 2.5 s (its timers pause) and slows it 20%. Only a leg break staggers it; a Perfect does not. Breaking all four brings it down: its footprint shades red for 1.2 s, the hull drops to the floor (30 to mechs, 400 to enemies under it) and takes 25% of its full hull health. It can no longer walk, claw or stomp; its eye stays open, and the barrage and any rider go on.
- **Immunities:** Blackout shuts the hull off for 3 s (riders the full time); it ignores Decoy, never takes pods and is never shoved.
- **Rewards:** 40 Bandwidth on the kill and 9 for each leg or platform; scrap × 1.25 the Juggernaut's. Killing it adds it to the bestiary.
- **Pace:** a pair breaking the legs drops it in about 100 s; a solo pilot in about 4 minutes.

## The district

Each mission is a State district, one hand-made map with the same streets on every run, up to 96 m tall: the Undercity is about 768 by 512 m and the Foundry Belt about 600 by 480 m.

- **Shape:** 20 m streets between buildings of varied height, plazas, alleys and a raised overpass deck on pillars. Street level has headroom for a standing mech; the deck spans are the main collapse targets.
- **Building kinds:** noodle shacks, clinics, transit buildings, State annexes and megacorp towers, each with its own colour and read, so a street says whose street it is.
- **Bands:** five height bands from the Undercity to the podium.
- **The Undercity** is about 768 by 512 m and up to 96 m tall. Its layout: slums in the west, the overpass deck through the middle, then the civic strip, the podium and the Uplink area with its hospital and metro station in the east. It is built from the kit's buildings. Slum buildings are whole buildings: each is walkable round, breakable chunk by chunk, and never leaves a gap a mech cannot pass. Band 1 is the western half of the slums and band 2 the eastern half up to the east lane. It offers a good mix of wide streets, narrow lanes and rooftops: roofs are routes too, reached by jumping up from the street.
- **Routes:** every district is connected: a mech can walk from the insertion to the podium and the Uplink, and a broken chunk can open a new route or reroute enemies round the rubble.
- **Drop-in:** pilot 1 lands at the insertion, pilot 2 beside them.
- **Vaults and relays:** the Undercity holds four State vaults with their cameras, and 3 hand-placed relays spread over the map: a slum roof, the overpass and the megablock row (see The Uplink raid).
- **The Undercity's Liberation zone:** the market square on the slums' main street, in band 2, with three State cameras round it and its own insertion about 75 m down the street (see Liberation). First Light plays on its own small walled-off corner of the same slums (the Undercity keeps its whole slums) and its zone sits 28 m down the street from where the mech drops, outside the Krew garage side; its training runs along that street (see First Light).
- **The Uplink:** the terminal at the foot of the node, about 96 m from the far end, centred across the podium. Round it: a 63 m disc of clear floor (the fight floor, the whole 55 m zone plus 8 m); then an edge band of breakables (light masts, a State monument, poster boards, kiosks, barricades, parked vehicles, planters) with wide gaps to run through; then a hospital, a vault tower and an elevated metroliner station whose stopped train falls with its span. At least 10 pillars stand within reach of the Juggernaut's pillar slam. The boss's adds and the charge trickle land in spawn pockets outside the band.
- **The Foundry Belt's new map, "The Works"** (**In progress**, [GDD-D238](../decisions/gdd-decisions.md)): a new hand-made map of the Foundry Belt at epic scale, built from heavy industrial pieces under the Foundry's own smog sky; it replaces today's Foundry Belt map when op 2 switches to it. For now the Uplink raid is its only mission (no Convoy or Sabotage on it). The pilots drop in the south west and cross a street band of 20 to 30 m lanes with a pipe canyon, pipes at 14, 22 and 32 m. The three relays sit on the stove deck (8 m up), the conveyor bridge (16 m up) and the line hall floor. North of the line hall, joined to it by two doors and a 60 by 40 m gate, stands the State's war factory, a proving hall about 340 by 206 m and 80 m tall that the pilots walk into, where the State builds war machines: colossus hulls in jig scaffolds, bridge cranes carrying hull plates, State screens round the terminal. The Uplink is inside it: the 63 m disc of clear floor round the terminal, solid climbable tiers at 8, 16 and 24 m east and west of it and a gallery along the south wall, so the Warden has room to move and climb. Its hero structures do not break.
- **Fairness:** every district can be walked from the insertion to the Uplink, puts the Uplink well away from the insertion, keeps clear floor under the whole zone, and has streets wide enough for two mechs side by side.

### Destruction

- Buildings break in chunks: a breach at street level is big enough for a mech to walk through. Pillars and buildings hold up what is above them.
- Chunks show cracks before they break. When a chunk breaks, anything no longer connected to the ground creaks for about a second, its footprint shades red, and then it falls as one piece. Break one pillar and a deck is cantilevered; break both under a span and it falls.
- **Landing:** a collapse crushes enemies under it for 400 damage and hurts mechs for 30. The rubble blocks the street until it is shot away. A big piece scatters scrap cubes.
- **Demolition:** an enemy killed by a collapse drops 15% more scrap, and a "CRUSHED ×N" callout counts the kills from one event.
- **Terrain reshaping:** heavy weapons carve breaches and new doorways, so cover and flanking routes change every mission. Damage lasts until the mission ends.

## Co-op

Two pilots share one mission and one district, one mech each. The host runs the room; the guest joins with a room code or over the LAN.

- **Opens after the onboarding** ([GDD-D249](../decisions/gdd-decisions.md)): CO-OP, and a join link on the web, open once the pilot's campaign has played the opening and finished First Light's training. Before that, or with no save, CO-OP says "Finish First Light's training to unlock CO-OP." and stays on the title.

- **The room** plays the host's seed and tuning, never above the highest climb step every pilot has reached. Each pilot brings their own build, parts, upgrades and Netsight powers.
- **Colours:** pilot 1 wears pink tags and cyan lamps, pilot 2 cyan tags and pink lamps.
- **No friendly fire:** player weapons only hurt enemies. Mechs are hurt by enemies and collapses, and a Juggernaut ricochet bolt hits whichever mech is in its path.
- **Wallets:** each pilot keeps their own mission scrap from the cubes they pick up, and banks it into their own save.
- **Partner down:** the other pilot fights on, and the downed pilot's camera follows them under a banner that says they go with the team if it extracts.
- **No revive** ([GDD-D152](../decisions/gdd-decisions.md)): a downed mech stays down for the rest of the mission; it goes with the team if anyone extracts. In a Convoy too: a checkpoint no longer stands a downed pilot up, and a full team wipe loses the mission and the op like any other, after the delivery as well as before it (**Planned**, [GDD-D161](../decisions/gdd-decisions.md)).
- **The Relink spike** ([GDD-D162](../decisions/gdd-decisions.md), [GDD-D240](../decisions/gdd-decisions.md)): the one exception, a black-market chip bought only at the Night Bazaar (see The campaign), never at a Chapel. A pilot carries at most one, kept across missions, ops and a lost op until it fires, never into a new campaign. **Built solo:** in a solo mission, when you would go down it fires: RELINKING, a 1.5 s reboot where you stand (no input, no damage), then RELINKED, standing up with 50% of max armour and 3 s of no damage. **Planned in co-op:** in every mission type; when the whole team is down, one spike fires: the pilot who went down last if they carry one, else pilot 1's before pilot 2's. After a 1.5 s reboot the mech stands up where it fell, with 50% of its max armour and 3 s of no damage solo, or 30% and 2 s in co-op. While a partner is up, they can jack a downed pilot's own spike by holding E for 3 s within 5 m of the dark frame (letting go starts over), for 30% and 2 s. Only the downed pilot's own spike brings them back: a pilot with none stays down. The spike is spent the moment it fires, whatever happens after (a leave, a quit, a crash or a lost mission). A relinked pilot is not down at the extract and banks as normal, so a partner relinking a downed pilot just before the extract saves their pay.
- **Down at extract:** if anyone on the team extracts, it counts as a success for every pilot, including one whose mech is down: they move on with the team. The downed pilot banks nothing from that mission, in an op and on the climb ([GDD-D136](../decisions/gdd-decisions.md)).
- **The room's mission:** the room plays the host's op step at that op's tuning, or First Light if the host has not taken the Undercity's op (never with the training); a host with no op in progress plays the climb.
- **Results:** each pilot's own climb moves on its own: an extract advances a pilot's step (unless the room played below it), a death sends that pilot's climb back to step 1. A pilot who leaves mid-mission takes a death; if the guest leaves, the host fights on alone; if the host leaves, the mission is over for both.
- **Pause:** Esc (or opening the feedback form) by any pilot pauses the mission for every pilot: the world stops on the same moment on every machine and everyone sees the pause screen with who paused. Either pilot resumes; resuming runs a 3 s countdown shown to both, and Esc during it pauses again. Each pilot starts at most 3 pauses in any 60 s and holds the mission paused for at most 120 s in all per mission (past either limit Esc opens the menu and the mission keeps running for them); a pause ends by itself after 300 s through the same countdown; if the pilot who paused leaves, the countdown starts; if the host leaves, the mission ends for both. No timer, wave or meter moves while paused.

**Ping (the team marker):** any pilot can drop a Ping with the middle mouse button where the crosshair points, or at the Netsight vision cursor. It reads "Here" on the ground, "Enemy" on an enemy (and follows it), "Pod" on a pod and "Crate" on the salvage crate. Every pilot sees it in the dropper's colour with its label, distance and an edge arrow, plus a short sound. It lasts 8 s (sooner if its target dies or is taken), each pilot has at most 3, and pinging your own Ping again removes it. It changes nothing in play. It works solo too.

## Interface

One look on every player screen: cream paper panels in the ink fonts, crew pink and cyan, State red only on State things.

- **Title:** the Metr0niks logo (the game's one title, [GDD-D152](../decisions/gdd-decisions.md)) over a looping diorama of the garage. One main button, CONTINUE, or NEW CAMPAIGN with no save; with an op waiting at an Unknown stop it names the next step (CONTINUE: UPLINK RAID) and goes back to that stop; under it NEW CAMPAIGN · CO-OP (open once First Light's training is done, see Co-op) · COLLECTION · SETTINGS · QUIT. A "Have a save code?" card loads a save code. With a save, NEW CAMPAIGN and QUIT ask once and offer to copy the save code first.
- **Garage:** see Garage. Two tabs named for the Krew, PARTS · SPOOKY J and POWERS · DZ33, the scrap count, a SAVE CODE button and TO METR0NIKS (BACK TO LOBBY in co-op), which opens the city map.
- **City map:** Dao's webcam feed top left (solo); the planet-sized city with its four districts in story order, each with the Krew's objective, its state (KREW-HELD, CURRENT, COMING SOON or LOCKED) and its Uplink (UPLINK TAKEN or STATE UPLINK); a route card for the selected op with Start, Resume, Sweep or Leave op. The route shows each Unknown stop as **?**. On arrival the stop's screen follows the mission report, full screen: a "?" lifts off to show its title (CHAPEL, NIGHT BAZAAR or THE DEFECTOR) over its animated art, like the title's diorama, with its choices as cards over the art (see The campaign), then Repair as an option card where the stop has it, a pink CONTINUE that names the next step and a dark SAVE & QUIT. Esc at a stop backs out of a selected Defector deal; with none selected it leaves to the title, the op waiting at that stop ([GDD-D237](../decisions/gdd-decisions.md)).
- **Drop splash:** starting a mission shows the district's panel full screen for about 2.5 s while the mission loads: the op line naming the op, the mission and its type (OP 1 · FIRST LIGHT), the district's name, a MISSION card (the mission type and a line on how it runs and ends), and the one-line job. Any key skips it after 1 s; Esc goes back to the garage. There is no briefing screen and no second confirm.
- **Mission HUD:** bottom left, ARMOUR, HEAT (orange and LOCKED with seconds during a lockout) and BANDWIDTH as outlined bars, Bandwidth in ten segments with a marker at each power's cost that lights when the meter covers it. Under them the Netsight powers sit as their own strip, the cast list ([1] BLACKOUT 40, [2] DECOY 25, a [3] when the third slot holds a power, [R] TRACE, and [Q] with its cooldown when a shoulder active is fitted; vision shows the powers once First Light's hunt begins). Active effects such as Overclock with time left and the crew comms card sit top left. The radar sits bottom right (below). Scrap sits top right. The objective strip sits top centre (below). A cursor ring shows heat and ATB charge, the timing ring shows during a press, and the combo sits beside it. Marks show a wave's last enemies, edge marks show shooters off screen, and toasts announce waves, splice responses (RESPONSE INBOUND), pods, collapses and partner events. Tips and pods sit bottom centre.
- **Radar (Krew Ears):** a round scope, camera-up, 60 m, with faint building outlines. A subtle pulse ring leaves the centre every 2.4 s. It paints State units any mech can see as solid blips by shape, and a unit behind cover only when it made noise in the last 3 s (a shot, a landing, a stomp, a guard site waking), as a hollow ring at the spot heard. Blips fade over one turn of the pulse and never move. Trace paints what it reveals solid while the reveal lasts, those out of range on the rim. A patrol landing flashes a red chevron on the rim; an Alert Level up ripples the scope; from Alert Level 5 the rim turns State red. Relays, the terminal, the zone, State cameras once seen, the partner, Pings and the boss show as pips. Hidden while the Netsight map is open. Reduced effects swaps the pulse for a whole-scope fade.
- **Objective strip:** the top centre holds exactly one short line, what to do now, and under it one progress readout for the mission type: no wave counter, no kill count, no distance or direction. Direction and distance live on the world markers only (a relay's beam label, the terminal's beacon, the Liberation zone, a State camera's marker) and their edge arrows off screen. Wave and response arrivals and Elites are announced by a 2 s toast under the strip, and the last few enemies keep their marks.
  - **Liberation:** HOLD THE BLOCK while the segment fills (GET IN THE ZONE when nobody is inside), CLEAR THE WAVE while its kills are left (a lock tick on the full segment, pulsing once the last few are marked), STATE IN THE ZONE while it is contested, over a bar of five segments, one a wave, with the Elite waves marked; while any State camera stands, three camera pips sit beside the bar; BREAK THE CAMERAS once the bar is full with a camera standing; then LIBERATED · EXTRACT ▸ ENTER over the 6 s run-out. In First Light's training the line is the beat's, naming its key.
  - **First Light:** the training's beat lines, then SWITCH ON NETSIGHT, TRACE THE CAMERAS and LEAVE NETSIGHT, then DESTROY THE CAMERAS over four camera pips, then SECURE THE AREA over a bar of three segments, one a wave, with the Elite wave marked, then LIBERATED · EXTRACT ▸ ENTER over the 6 s run-out.
  - **Uplink raid:** SPLICE THE RELAYS, then HACK THE UPLINK, over three relay pips; no strip line while the boss is down on the field (the boss bar below carries the fight and the zone bar); and at 100% with the boss dead EXTRACT ▸ ENTER, a single stamp whose 6 s run-out extracts the team. Krew comms (see Audio) type in through the extraction. The Uplink has one player-facing name, **Uplink**; "Upl1nk", with the 1 in crew pink, is only occasional comms flavour.
- **Convoy clock:** the FIREWALL clock sits top centre, large, and turns red and ticks under 0:30; each add pops beside it, or MAX when the cap swallows it. In overtime it reads OVERTIME in red over the 60 s bar and the fuse, with HOLDING while you hold. A truck lost to the clock reads KILL SWITCH FIRED on the report. **Planned** ([GDD-D169](../decisions/gdd-decisions.md)): the generator's energy shows as a bar with the truck, edging red at a brownout; a banner names each checkpoint and what it gives; and incoming drops and ambushes show as edge arrows on the street 5 s before they land.
- **Boss:** as the Juggernaut lands a banner reads JUGGERNAUT across the screen once (WARDEN for the Warden), and nothing else is called out: about 3 s after it lands Spooky J says one line, "Focus on the boss only! Target his weak point and all the rest will die with him!", once per Uplink raid, the Warden too. The boss bar docks top centre, lettered with its name, with a fill that heats red while a weak point is open, phase pips, a resist strip and the zone bar; while a weak point is open, WEAK POINT! shows in hazard yellow beside it; while the boss's body would cover it the bar moves to the lowest free band. While the boss lives, a thin red tether ties it to every unit it called. When it dies the tethers snap and those units burst one after another, nearest first.
- **Netsight map:** a header with the Bandwidth bar and the objective line; a controls card; a legend on L. M returns to the street; Esc opens the pause.
- **Pause:** Esc, opening Settings or the feedback form pauses the mission, in co-op for everyone (the screen says who paused, either pilot resumes, and a 3 s countdown runs before the mission moves again); the window losing focus pauses only in solo. Three panels: RESUME, SETTINGS, ABANDON MISSION (it asks once: leaving counts as a death), and the tips row; a MISSION note naming the op, the district and the mission type, with a SAVE CODE button; and the controls for the fitted parts and the cast slots.
- **Wave report:** in each of a Liberation's breathers a strip under the wave-cleared toast shows that wave's kills, damage dealt and taken, Perfects and scrap. The game never pauses for it.
- **Mission report:** an extract is a **receipt** from the Krew garage: the mission's scrap by source (kills, spans dropped, the mission's pay or bounty, Dao's pay for torn boards), the cubes left on the floor, the salvage crate's item if you carried one, a NEW line with the bonus for the new posters banked (the new cuts shown on cards beside the receipt), and one BANKED total counting up under a BANKED stamp, with BACK TO THE GARAGE and SAVE CODE. When the mission tore a board or met a new monster, a Collection line under it gives the pilot's all-time Torn count and the posters collected out of 14, and names the new monsters. A death is a **MECH DESTROYED** card: what was lost, what is kept, how far you reached (in a Liberation the wave; in an Uplink raid the stage: RELAY n OF 3, THE HACK, or the boss by name, THE JUGGERNAUT or THE WARDEN), and a button back to the garage. No screen of an Uplink raid says "wave". In co-op each pilot's receipt also says whether the partner made it out, went down or is still in the mission.
- **Save code:** the one code the player sees (it carries the campaign, see Death, victory and the climb), behind a SAVE CODE button on the report, the pause and the garage; the button copies it. The garage has no seed field (kr0, 2026-11-21): a typed seed comes only from the dev console.
- **Control hints** ([GDD-D245](../decisions/gdd-decisions.md)): when a pilot needs a basic control, key caps appear in the middle of the screen with one word under them, never a sentence: W A S D and MOVE after standing still, SPACE and SHIFT for jets and dash, LMB for FIRE with an enemy in view and no shot, RMB for HEAVY. In First Light's training each beat shows its caps once the pilot has been stuck on it for 6 s and has not done it; elsewhere the tip clocks below decide. The hint goes the moment the control is used. Krew lines coach the idea, never the key.
- **Teaching:** no tutorial screens or cards. First Light's training is the one place the game leads the pilot by the hand (see First Light's training); elsewhere it teaches through the district and short nudges: when a feature goes unused (moving, jumping and dashing, firing, the heavy, Trace, Netsight, casting) a small tip nudges you, and a tip marks the first time an important moment happens (first overheat, first Elite and its crate, the zone charging; the boss fight has none). One at a time, never while you are taking damage, never again once you have used the feature. Tips can be turned off in Settings or hidden for the mission with H.
- **Settings:** camera view, master, music and effects volume, mouse sensitivity, invert Y, Show tips and reduced effects (also F8 in the mission: every motion becomes a fade), Radar (on or off, default on), plus display (colour vision: Off, Protanopia, Deuteranopia or Tritanopia, which remaps the key colour signals to palettes that stay distinct) and diagnostics (VSync, render scale, FPS monitor, an opt-in performance log and a bug report), saved on this device. Keys can be remapped in a key file; a Keys row in Settings is **Planned**.

## Feel

Presentation only: none of it pauses or slows the fight.

- **Hit-stop:** on a Perfect the impact and the struck enemy hold for a short beat, the lens punches in and back, and a grade stamp slams at the impact point.
- **Grade stamps:** PERFECT, GOOD or MISS at the impact, with the combo number beside a Perfect; a Tandem stamps TANDEM in both pilots' colours.
- **Callouts:** "SPAN DOWN" when a span falls, "CRUSHED ×N" for a collapse's kills.
- **Holding E:** a keycap pop as the hold starts; a fill ring on the object and on the reticle with a rising tone and a click each quarter; on completion a flash, a small lens punch, a stamp (SPLICED, CRACKED, HACKED) and a lock-in clunk.
- **Multi-kills:** kills within 1.5 s of each other raise DOUBLE KILL, TRIPLE KILL, QUADRUPLE KILL and DEVASTATING over your mech, each bigger and louder.
- **Readable threats:** every enemy attack has a tell you can see and hear: the walker's ram lane on the ground, its sprint's flaring back strip and its stomp ring, the Riot Captain's spear aim line and surge ring, the sniper's tracking laser and lock tone, the Bulwark's bash fan, the Juggernaut's shield plates and throw ring.
- **Krew screens** (**In progress**, [GDD-D269](../decisions/gdd-decisions.md)): the Krew take over the Undercity's ad screens. When the crew splices a relay, State and megacorp screens nearby tear and flash a Krew frame for a moment. When the Uplink is activated, a pink signal front spreads from the terminal and every screen it reaches glitches into the Krew's pirate broadcast (THINGS ARE NOT OK, UPLINK HACKED, BE FREE, EAT REAL FOOD) while the State's eye figure on the plaza by the Uplink breaks into the Krew's slashed 0. During the hold the State fights back with SIGNAL RESTORED cards, losing ground as the zone charges. Once the Uplink is taken every screen stays Krew, and on later visits to a KREW-HELD Undercity the screens show their usual faces and every so often one glitches into a Krew broadcast and back. A reduced-flashing option holds the screens still.
- **Caps:** shake and hit-stop have hard caps so the screen stays readable.

## Art direction

The look is **ink cyberpunk**: heavy brush outlines, hatching and flat washes, as if a comic page were lit by neon. The full guide is the [art bible](../art/bible.md); reference art starts at [art/CANON.md](../art/CANON.md).

- **Day to night:** a mission starts in daylight: a blue sky with flat inked clouds, cream sunlight, signs and lamps dark. When the Uplink is activated and the Juggernaut lands, the sky turns through a warm dusk to night over 45 s: lamps, then signs, then windows light up room by room, and neon takes over. The climax of every mission happens at night.
- **Night:** indigo sky with pink and cyan neon glow, sodium street lamps, lit window runs, sign light spilling onto walls, haze in the distance. Neon is the only saturated light.
- **Colour rules:** pink (`#ff4f9a`) and cyan (`#38e1ff`) belong to the Krew. The State's units and their lasers are **red** on dark gunmetal; government red never goes on a Krew mech, and pink or cyan never on the State. Each building kind keeps its own muted colour, below the neon.
- **The Krew's mechs:** hand-made and loved: rounded torsos, asymmetric bolt-on parts, visible repairs, one big readable tool. The default skin is Night Krew: graphite plates with glowing neon tags and lamps in the pilot's pink or cyan, and a neon edge line.
- **The State's units:** issued and identical: hard angles, symmetry, matching panels, many small red eyes, hazard bands. The Elite, the Riot Captain, is an officer torso on a four-legged ram base, trimmed in white-gold, with a riot gun for a right forearm and a police shock spear held upright in its left hand.
- **Readability:** a unit reads by silhouette and one colour block at game zoom, and every enemy has lamps so it reads in the dark.
- **Never:** real brands, logos or cities; gore.

## Audio

Direction: synthwave and retrowave. Analog-style synth bass, gated reverb drums, arpeggiated leads and neon pads. Effects are chunky, mechanical and punchy with a synthetic edge: servo whine, heavy metal impacts and filtered sub-bass for big hits. Music follows the mission; effects carry the information the player needs.

- **Mix:** warnings (collapse creak, enemy tells, overheat, low armour) always cut through. The ring's grade sounds play on release with no delay. Rapid repeats (minigun, pickups, block hits) vary in pitch and are limited in number. In co-op the partner's sounds are slightly quieter.
- **Music:** title and garage theme; the drop splash; a combat loop for the waves; a harder boss layer while the boss is alive; a breather between waves; the extract sting; the climb-over sting; the victory theme.
- **Effects:** every mech action (steps, dash, jet, servo, hits, alarms), every weapon and its grade, every enemy's drop-in, tell, attack and death, Netsight (open, gain, cast, Blackout power-down and reboot, Trace sweep, Decoy hum), the city (block hits, chunk breaks, collapse creak and impact), pods, scrap pickups, the Uplink (beacon, hold tone and lock-in, charge), and the interface.
- **Krew comms:** short lines on the comms card, each with its speaker's portrait and a few variants per moment: Dao Mandela (get to the Uplink, crate opened, extract, the Alert Level rising and at full), Dz33 (terminal in reach, hack started, Netsight ready, nobody in the zone, the State's traffic as the Alert Level runs high) and Spooky J (zone grown, the one line when the boss lands, overheat). "Upl1nk" is the occasional leet styling of the official name Uplink, always with the 1 in crew pink. A dry cockpit voice takes warnings (heat critical, armour critical, pod inbound, pod lost). Never more than one line every 3 s. **In a Convoy** (**Planned**, [GDD-D169](../decisions/gdd-decisions.md)) the Krew radio the key moments: Dz33 the systems (the generator start, the alarms, the clock start, 0:30, overtime, energy at 25% and at 0, a cell spotted while energy is under 60, a cell loaded and a pink turret lost once an act each, a turret hacked, a clamp bolted) and Dao the cargo and the truck (the depot and what the load is worth, each checkpoint, truck armour at 25%, the dock, the last load, the delivery). Dao's checkpoint and act lines go first, and any other line waiting more than 4 s is dropped.

## Content

| Content | Count |
| --- | --- |
| Modes | 1, missions, solo or two-player co-op |
| Ops | 4 on the city map; 2 playable (the Undercity and the Foundry Belt), the rest wait for their districts |
| Mission types | 5: First Light, Liberation, Uplink raid, Convoy, Sabotage |
| Tuning steps per climb | 5 |
| Waves | 3 in First Light, 5 in a Liberation; none in an Uplink raid (a stream, three splice responses, then the boss and its adds) |
| Enemy types | 6: riot drone, police walker, Elite, rooftop sniper, tick drone, Bulwark |
| Bosses | 2: the Juggernaut (the Undercity's Uplink) and the Warden (the Foundry Belt's Uplink) |
| Parts | 22 in 6 slots and 3 rarities (4 free starters) |
| Upgradable weapons | 9, two upgrades each |
| Netsight | 3 powers and Trace, two upgrade levels each; up to 3 slots |
| Pods | 2: Field repair, Overclock |
| Sector conditions and twists | off for now (3 of each designed, in the backlog) |

More bosses (the sniper bosses, the Juggernaut on an overpass in wave 3), enemies (the Wrecker), parts, pods, conditions and hazard props are designed and waiting in the [backlog](backlog.md).

## The campaign

The campaign turns one mission played over and over into ops across the city. The rules, numbers and mockups are in the [campaign spec](plans/2026-11-16-campaign-spec.md); the choices are [GDD-D123](../decisions/gdd-decisions.md) to [GDD-D127](../decisions/gdd-decisions.md) and [GDD-D129](../decisions/gdd-decisions.md) to [GDD-D132](../decisions/gdd-decisions.md). Each part below says whether it plays today.

**Built (on main, 2026-11-18)**

- **The opening** ([GDD-D181](../decisions/gdd-decisions.md)). NEW CAMPAIGN opens on a short intro reel of the city ([GDD-D257](../decisions/gdd-decisions.md)): grey citizens bowed over their phones in the rain under State boards, bays of people who never take their VR visors off, a queue at a megacorp kiosk under the EMOTION CONTROL ad buying calm by the pill, and the State's eye locking a reticle on every head; then the picture tears in the Metr0niks glitch and the Krew's signal breaks in. A press ends the scene on screen; the reel is never skipped. Then Dz33 makes contact in a transmission (a webcam window with the line typed out, glitching in like every Krew transmission; every Krew line to the pilot is a transmission, and Esc skips one). After the contact the city map plays as a short cinematic: the camera eases in on the planet in a simplified view, with no back button, Dao feed, bank, op chip, district card or key hint; every district is locked and the one more node, **KREW'S GARAGE**, is selected and pulses amber; the camera zooms into it and the game cuts to the garage. Esc or Enter only hurries a beat; nothing can be skipped. The Krew's garage node stays open all campaign (GO TO GARAGE) on the map afterwards. On the first visit the garage shows no UI, only the bay, while Spooky J's first line plays; closing it glitches the UI in. In the garage the pilot has no frame until they pick one and press EQUIP, which fits every default part (Spooky J); then they calibrate each Netsight power by clicking it (Dz33). TO METR0NIKS goes live once the frame and the powers are done and opens the city map, where the Undercity is now open. The first time it opens the map after these beats, Dao greets the pilot in a transmission from his webcam feed: "This is the city map, where we plan our operations against the oppress1ve State." It plays once a campaign, in solo, and pays no scrap. Each beat plays once a campaign, and nothing skips one ([GDD-D249](../decisions/gdd-decisions.md)): Esc only hurries a Krew line. Quitting during Dz33's contact plays the opening from the contact again on CONTINUE; past it (the cinematic included), CONTINUE picks the garage beats up in the garage.
- **First Light.** A new save starts with **op 1**, the Undercity's op at tuning 1: **First Light**, the onboarding mission and the pilot's first (a solo pilot's first run of it is the training, see First Light's training; then it is a camera hunt and three waves, see First Light), then an Unknown stop drawn at random as on any route, then the Undercity's Uplink raid, which ends with the Uplink flipping to the Krew. A First Light or Liberation extract goes on to the stop. Only the Uplink raid's extract takes the Undercity's **Uplink node** (on screen: UPLINK TAKEN, and the district reads KREW-HELD on the city map, [GDD-D151](../decisions/gdd-decisions.md)) and opens the city map.
- **Undercity taken.** After the report of the first solo extract that takes the Undercity's Uplink node (not a Sweep, not as a co-op guest), credits roll over the city map, about 40 s, matching the website's credits page: each person under their role (kr0, mushislove, My Love Mhz, Stumoya, Dz33, Y-hat, Spooky Johnson), then the Unity asset packs, fonts, art and AI assistance; Space, Enter or Esc skips to the end. Then one card: UNDERCITY TAKEN, a line saying the next districts are still being built, CONTINUE (the city map with the Foundry Belt selected) and FEEDBACK (the in-game feedback form), with "Press ? to tell us what you think" (the ? key opens the form, as everywhere). It shows once a campaign, at that moment only.
- **The city map** (the garage's TO METR0NIKS; Dao's webcam feed sits top left): the city drawn as a planet covered in city, with the four districts on it joined by the Krew's route in story order ([GDD-D172](../decisions/gdd-decisions.md)), and a card per district: KREW-HELD, CURRENT or LOCKED, and its Uplink (UPLINK TAKEN or STATE UPLINK; the Foundry Belt's card names the Warden there). A selected op shows the Krew's objective there, its route card (the steps, who waits at the Uplink, signature rule) and what it gives. Op 2's reward reads **Longshot · COMING SOON**, and the garage shows the Longshot greyed with COMING SOON, until frames are built (see Frames and a simple kit, Planned). Completing an op takes the district's Uplink node for good and unlocks the next district; unlocked districts stay unlocked. The order is the story's: the Undercity unlocks the Foundry Belt, then the Ministry Core, then the Glass Quarter. A taken op can be replayed as a **Sweep**: the same district and missions, for 60% of the scrap and no crate. Once op 1 is taken a solo pilot replays it as a Sweep, all three steps and never the training; Drop in never brings back the climb. An op whose district or route holds something that is not built reads NOT BUILT YET and cannot start (no stand-ins, kr0 2026-11-18); today only the Undercity and the Foundry Belt are built, so that is ops 3 and 4.
- **Op rules.** One op at a time (leave it to start another). A mission is lost when the whole team is down, or when the pilot quits or the game crashes mid-mission, and losing a mission loses the op: it starts over from its first mission with a fresh Alert Level and full armour, and its stops are drawn again. Op 1 is no exception: a lost Uplink raid sends the pilot back to First Light. Quitting at an Unknown stop or the city map keeps the op. Kept: the bank, parts, vows, Bazaar weapons, unlocks, taken districts and the collection. Lost: the mission's scrap and crate, the op's progress and armour, its stop choices and its Stolen plans. A mission any pilot extracts from is still won. Armour carries from mission to mission with no floor. Refits (frame, parts, powers, upgrades) happen only in the garage before an op's first mission; a weapon bought at the Night Bazaar is the one exception. When the team extracts, every pilot present moves on and takes the node, but a pilot who was down banks nothing from that mission. Progress is carried only by the save code.
- **Routes.** An op is a district plus a fixed sequence of missions and Unknown stops ("?"), ending in its Uplink mission:

  | Op | District | Tuning | Route |
  | --- | --- | --- | --- |
  | 1 | Undercity | 1 | First Light, ?, Uplink |
  | 2 | Foundry Belt | 2 | Convoy, ?, Sabotage, ?, Uplink |
  | 3 | Ministry Core | 4 | Sabotage, ?, Convoy, ?, Sabotage, Uplink |
  | 4 | Glass Quarter | 5 | Sabotage, ?, Convoy, ?, Uplink |

- **Unknown stops.** Every step of a route that is not a mission is an **Unknown stop**, shown as **?** and labelled UNKNOWN until the team arrives. A stop is not a checkpoint: a lost mission loses the op, and quitting at a stop keeps the op there. On arrival it is a **Chapel**, a **Night Bazaar** or **Meet the Defector**, each equally likely among the types this run of the op has not drawn yet, so an op has at most one of each (a route with more stops than types would draw its extra stops from every type). The type shows only on arrival.
  - **Drawn anew each run.** Each time an op is run (started fresh, run as a Sweep, or started again after leaving it) its stops are drawn again from the campaign's seed, so the same op can bring different stops. A quit and resume never redraws: a stop met again shows the same type and the same choices. Only starting the op again does, after a lost mission or leaving the op, and that means replaying every mission before the stop.
  - **One choice a visit.** Each stop's choice is made once a run: take a vow or a deal, buy at the Bazaar, or walk on. Met again in the same run (a quit resumes there), the stop shows its art and what was taken, with Continue and Save & Quit; repair stays open. Starting the op again resets that op's stops.
  - **Repair.** Only the Chapel and the Night Bazaar repair. Every op with stops has two, and any two different types include one of them, so every op offers a repair somewhere.
  - **Co-op.** In a co-op mission every Unknown stop plays as a Chapel with repair and no vows, and the Defector's deals apply to solo missions only.
- **Chapel.** A Chapel is a small chapel with plants, a pocket of calm in the city. Arriving, the pilot sees it full screen and animated, like the title: a friendly cyberpunk Catholic chapel with candles, stained glass and plants. Each visit shows one of three chapels, picked per visit so repeats vary: a furnace chapel in the Foundry, a shrine under an overpass, or a rooftop glasshouse; a Foundry Belt op shows its furnace chapel about half the time, and a stop keeps its chapel across a quit and resume. Every Chapel repairs to full for free (the button reads "Repair to full (free)"). Over the art sit **3 vows** drawn at random from five, Still Water, Glass, Swarm, Overdrive and Quick Feet, less any the pilot holds (fewer when fewer are left); the pilot takes **one** or walks on with none, then repairs, continues or saves and quits. The offer is drawn with the stop, so quitting and resuming shows the same three. A vow passed over is not used up: a later Chapel, in this run or another, can offer it again. A vow taken is **kept for the whole campaign**: every op, every tuning, every mission type, and a death does not remove it. Vows are never carried between campaigns: a new campaign starts with none. Vows stack (armour multipliers multiply). Each pilot's vows are their own; a co-op mission applies no vows and the Chapel screen says so. **Planned:** the room plays under the host's vows, shown to every pilot on the drop splash ([GDD-D144](../decisions/gdd-decisions.md)). Each vow card shows its lore line first and a stat line under it with icons, for example dash cooldown 1.0 s (was 1.3), max armour ×0.9. Stolen plans (the Defector's deal) and the Relink spike (the Night Bazaar's) are never vows ([GDD-D240](../decisions/gdd-decisions.md)). The five vows, each a change to numbers the game already has:
  - **Still Water** (buff): heat drains 25 a second instead of 20, and an overheat locks for 2.5 s instead of 3.
  - **Glass** (mix): max armour ×0.75; the heavy charges in 4.5 s instead of 6.
  - **Swarm** (mix): "The State will send swarms of bots." Every drone and tick drone comes twice over, each landing at half health: in a Liberation's waves, in every splice response and in the Uplink stream (a riot-drone group lands 2 drones for the cost of 1, and the opener lands 4). The boss's adds, the Juggernaut's enraged ticks, Alert Level patrols, vault squads, relay guards and the extra wave units the Alert Level adds are not doubled. Every alive cap on drones and ticks (a wave's, the stream's, Stolen plans' cap on marked drones and ticks) counts a swarm unit as half, and the doubling comes after a wave's caps; a doubled pair counts once toward a stream group's size, while the hunter cap counts every body. A swarm unit makes Alert Level noise as a normal one and pays half its Bandwidth; in a wave or a response it pays full scrap, in the stream half of what a stream unit pays, rounded up. The card states the cost as twice the guns firing on you.
  - **Overdrive** (mix): an Overclock lasts 22 s instead of 15, and the overheat at its end locks the mech twice as long (6 s).
  - **Quick Feet** (mix): the dash cooldown is 1 s instead of 1.3; max armour ×0.9.
- **Night Bazaar.** A black-market stall under the El: the stall's art full screen with **one weapon** over it, drawn from the exotic weapons the pilot does not own yet, plus repair at 1 scrap per 2 armour. The weapons are the Shotgun, Rail rifle, Bunker-buster cannon, Industrial mag-winch, Plasma cutter, Twin-pod siege mortar and Cryo flash-vent, at 75% of their garage price, rounded down (33 to 144 scrap); the card shows the garage price struck through and -25%. The pilot buys it (greyed when the bank is short) or walks on. It is owned for good and fitted at once, the one mid-op refit; the part it replaces stays owned. A pilot who owns every one finds the stall with repair and the spike only. Beside the weapon sits a fixed **Relink spike** card, 50 scrap at every alert (see Co-op, No revive): it takes no goods slot, never changes the weapon, and the pilot can buy both; a pilot who carries one sees it CARRIED ([GDD-D240](../decisions/gdd-decisions.md)).
- **Meet the Defector.** A State officer who wants out, met in a back alley, offers two deals, paid from the bank (greyed when short); the pilot takes one or walks on. There is no repair.
  - **Expunge records**, 40 × the op tuning's scrap scale (48 at tuning 2, then 56, 64, 72 at tuning 5): takes 1,000 points off this op's Alert Level at once, never below 0 (see Alert Level).
  - **Stolen plans**, 60 × the op tuning's scrap scale (72, 84, 96, 108): works like the Juggernaut's weak point. A pulsing weak-point-yellow marker sits on a mob, and a hit on a marked mob does × 1.5 (× 1.9 after Trace; see Damage order). Stolen plans exist for every State unit type: Police walker, Bulwark, Rooftop sniper, Riot Captain, Juggernaut, drone and tick, and the Warden. Each mob of a type with Stolen plans has a 1 in 10 chance to carry a marker for its life, set as it lands; at most 6 marked mobs are alive at once, at most 2 of them drones or ticks. A boss is always marked, and the plans add × 1.5 only while its own weak point is open. The screen offers Expunge records plus up to two Stolen plans cards, each a type not yet covered; every card shows the mob, the chance, the multiplier and the cost before any choice, and every deal takes two presses (select, then confirm). Not offered once every type is covered. Stolen plans belong to one op: their weak points last only to the end of this op, then they go away, and a lost op loses them.
  - **The cost:** taking Stolen plans adds 1,250 points to this op's Alert Level at once; the card warns of the jump and the level it lands on before the pilot confirms (see Alert Level).
- **The garage** is still today's garage screen, with a line for the op in progress; Spooky J's bench and Dz33's rig as places are not built.
- **The Foundry Belt (op 2)** plays on its own hand-made map, its route as in the table above. Its Uplink has 3 hand-placed relays spread over the map: the smelter yard in the far west, the furnace catwalk roof in the south (one jet up) and under the plate gantry in the centre (see The Uplink raid).

**Mission types**

- **Convoy** ([GDD-D129](../decisions/gdd-decisions.md), [GDD-D132](../decisions/gdd-decisions.md)): an Overwatch-style escort along one route; the truck moves only while a pilot is within 12 m of it (**Planned**, [GDD-D266](../decisions/gdd-decisions.md): with nobody in that field it creeps on its own at 1 m/s, one third of its rolling speed, only while no living enemy is near it, and never in a stop's work or a wait for a pilot, a barricade, a clamp or after the delivery; it halts 20 m short of every stop and route marker, which are reached only at rolling speed with a pilot in the field; a creeping truck earns the FIREWALL clock no time and holds no overtime, and the chip reads CREEPING instead of NO PILOT NEAR), never rolls back, and a destroyed truck loses the mission at once. A race against the State in three acts, about 10 to 12 minutes:
  - **The shield generator** (**Planned**, [GDD-D169](../decisions/gdd-decisions.md)): the truck carries a Krew-built shield generator. At the depot a pilot holds E for 3 s at the truck to start it, and the truck may roll from then. The shield draws on the district grid, so starting it trips the State's alarms. The alarms also trip by themselves 30 s after the drop, or at once when a pilot goes more than 40 m from the truck, alerts a garrison or fires on a State unit, so nothing is cleared ahead in silence. The alarms are 10 s of sirens; then the FIREWALL clock starts, the first drops are called, and the energy cells and their guards appear.
  - **Energy** (**Planned**, [GDD-D169](../decisions/gdd-decisions.md)): the generator holds 100 energy and burns 0.5 a second with two pilots, 0.4 solo, from the clock's start to the delivery, overtime included. Shield up, the truck takes 40% of all damage. At 0 the shield browns out: the bubble pops, the bar edges red, and the truck takes 70% of damage but keeps rolling. Major checkpoints 1 and 2 refill it to full.
  - **Energy cells** (**Planned**, [GDD-D169](../decisions/gdd-decisions.md)): up to 3 live at once, 40 to 90 m off the route, each guarded by 2 drones and a walker (one drone fewer solo). The first cell of act 1 is unguarded, 40 m out. Hold E for 1 s to take a cell; its carrier runs at 80% speed with no jets. Hold E for 1 s within 6 m of the truck to load it for +50 energy, only while the generator is at 50 or less. A carried cell discharges 45 s after it is taken, and a carrier who goes down drops it. A taken cell is replaced 20 s later at another site, whose guards pay no scrap and no Bandwidth.
  - **Turrets** (**Planned**, [GDD-D169](../decisions/gdd-decisions.md)): six State turrets, two per act: one within 35 m of the act's major checkpoint and one on the leg, 10 to 25 m off the route. A red turret sleeps until a mech first comes within 30 m after the alarms; awake, it fires 6 damage every 1.5 s at mechs in sight within 30 m, each shot after a 0.5 s laser tell, never at the truck. It can be shot down, or **hacked** after the alarms: hold E for 3 s within 4 m (letting go or a shove keeps the progress; two pilots do not stack), or from the Netsight map for 25 Bandwidth on a turret within 120 m of the truck. A hacked turret turns Krew pink for good and fires on enemies within 35 m at 15 damage a second; enemies target it, and when its armour (300 × the op tuning's walker health scale) breaks it goes dark and is never hacked back or repaired. Wrecks pay nothing, and a pink turret's kills make Alert Level noise but earn no scrap, Bandwidth or credit.
  - **The route:** three acts, each ending at a major checkpoint, on five stops. Act 1 runs through the weigh-gate (a contested capture; **Planned**, [GDD-D195](../decisions/gdd-decisions.md): the factory's giant door, opened by two held terminals, in the next round) to **checkpoint 1, the furnace gate** (a crane gate). Act 2 runs through the rail crossing (a signal box) and the barricade to **checkpoint 2**, a held stop: a pilot holds its ring as at the rail crossing, against a garrison heavier than the rail crossing's and a sniper. There is one route and no fork. Act 3 starts there and runs about 3:30, past two route markers, to **checkpoint 3, the dock** (the unload, its last load and the Elite). Solo, the barricade has 350 armour (700 with two) and the first Bulwark before checkpoint 2 does not come. The furnace gate has a covered bay for the truck (a roof and a wall on its open side) and its console about 30 m from the truck. The dock is a walled bay with two gates; the last load comes in through the gates, and a crane deck 14 m over the truck is a perch the jets reach and counts as with the truck. The unload takes 70 s solo or 80 s with two, at half speed while contested; solo, the last load drops at most 2 groups. The truck has ×1.5 armour solo and ×1.15 with two (by the pilots who started), and solo, enemies go for it only when it is no farther than the nearest mech. Cover (containers, slag carts, barriers) stands every 60 to 80 m along the route, outside the truck's lane and inside its 12 m ring.
  - **Checkpoints:** clearing a major checkpoint adds 2:00 to the clock (and, **Planned**, [GDD-D169](../decisions/gdd-decisions.md), refills the energy); clearing a minor stop (the weigh-gate or the rail crossing) adds 1:55; reaching the dock adds 2:30. Every cleared stop mends the truck 1/12 of its armour and lays one Field repair pod beside it for the pilots. A stop's console takes no hold progress while a stray ground enemy stands on its plaza or a Riot Captain is within 15 m of it. A banner says what each gives (CHECKPOINT 2 OF 3 · +2:00 · SHIELD FULL). Checkpoints are chapter ends, never places to start again after a wipe.
  - **Firewall clock:** the Krew has hacked the State's truck, and Dz33 holds a firewall between it and the State's kill switch, but not for long. A big FIREWALL clock counts down to losing the firewall; at 0:00 the State can fire the kill switch. It starts at 3:00 when the alarms end and never holds more than 5:00 (time added past that is lost). The two route markers on the long last leg add 1:00 as the truck passes with two pilots alive, or 1:15 with one, and the drop before each marker is led by a clamper. The clock stops at the delivery, and the time left pays each pilot with the truck 1 scrap per 10 s, × the op tuning's scrap scale. It is separate from the Alert Level and never feeds it.
  - **Overtime:** at 0:00 the mission goes on in OVERTIME while a living pilot holds: within 12 m of the truck or inside the current stop's control (the ring being held lights). While nobody holds, a fuse burns, 5 s solo or 3 s with two, and one overtime lasts at most 60 s even when held. When either runs out the State fires its kill switch and the truck dies in the street: the mission is lost, and with it the op. Clearing a stop, passing a marker or reaching the dock in overtime adds its time and ends overtime. A downed pilot never holds; a Relink reboot freezes the fuse and the 60 s.
  - **Clamps:** from act 2, the lead walker of every third drop, of the drop before each marker and of the dock's last load is a clamper: a Police walker carrying a clamp. At most one clamper still carrying its clamp is alive, and at most one clamp is on the truck. 3 s solo (2 s with two) within 5 m of the truck bolts the clamp on; solo, a clamper lands 60 m ahead; one still carrying its clamp after 40 s is recalled and lands ahead again; killing the clamper in those 2 s stops it, and a stagger delays it. A clamped truck stops (at the dock the unloading pauses) and the clock keeps running until the clamp is shot off: 150 armour × the op tuning's walker health scale, × 0.7 solo.
  - **Truck runners:** half of the walkers that come out of the State's doors along the route (every other one; never a clamper or an Elite) run for the truck instead of the pilots. A runner turns to fight as usual once a pilot hits it (a hazard the pilot tripped counts) or a pilot on its level (within 4 m of its height) comes within 10 m of it; a pilot on a roof or the crane deck does not turn the runners below.
  - **Marker repair pods:** solo, each route marker the truck passes lays a Field repair pod beside it (see Pods and the salvage crate), so the pilot can heal between fights by detouring to it. With two or more pilots the markers lay none.
  - **Spread-out opening:** solo, the last leg's opening, from checkpoint 2 to the dock, arrives in groups about 30 s apart (the door drop, then the lane holders, then the snipers and the clamper) instead of all at once. The enemies are the same. A team keeps the opening as it is.
  - **Hazard pours:** in a Convoy, the slag a hazard pours burns State enemies on the ground (walkers and Riot Captains; drones fly over it) at 50 a second, twice the 25 a second of a slag pool anywhere else, so a pack crossing it in a few seconds takes real damage. Pilots standing in it take what they took before. The Sabotage's slag pools are unchanged. It is the same for a team and a solo pilot.
  - **Spawn doors:** along the route, walkers, the clamper and the Elite come out of fixed doors 30 to 120 m ahead of the truck (nearest first, then alternating), riot drones launch from the hatch over that door, and nothing spawns behind the truck before the dock. Garrisons keep their posts and the dock keeps its two gates. Enemies come from doors and hatches only.
  - **Shootable hazards:** crew-fired props on the lane (slag pours, drops, bursts, live floors). A few deliberate pilot hits on a lit prop trip it (3 within 3 s, [GDD-D273](../decisions/gdd-decisions.md): a minigun round counts 1, a shotgun or rail shot, a heavy or a mortar shell 2, a bunker-buster blast 4; enemy fire never counts; [GDD-D247](../decisions/gdd-decisions.md)); each hit pops its marker, and its area shows on the floor only during the warning: 1.2 s of telegraph, then it fires once and is spent, and its kills belong to the pilot who did the most damage to it. A drop does 600 to every ground enemy under it and destroys a drone flying low over it; a burst does 300 at the centre to 150 at 10 m; a live floor does 40 a second to ground enemies for 6 s. They hurt mechs lightly (a drop 60 and a shove, a pour 10 a second and +8 heat a second, a burst at most 40, a live floor 15 a second and +10 heat a second) and never the truck or a clamp on it. A hazard does a quarter damage to a boss and never its weak-point bonus, never hurts a boss part or an enemy still dropping in, and never shoves a mech holding E. A burst hits only bodies on its own floor, never through a roof. A guard a hazard hurts alerts its site. Today the hazards stand in the Convoy and in the Undercity's Liberation and Uplink raid: six props, two gas cages that burst, a hanging sign and a billboard that drop, and two transformers that make live floors ([GDD-D206](../decisions/gdd-decisions.md), kr0 2026-12-01).
  - **Wipes:** a team wipe loses the mission and the op, before or after the delivery; if any pilot extracts at the dock, the team succeeds. No revive but the Relink spike (see Co-op).
  - **Delivered truck:** once the truck is DELIVERED it is no longer a target and takes no damage; the team still has to reach the exit. The destroyed-truck loss applies only before the delivery.
- **Sabotage:** plant explosive charges at several guarded sites across the district. Districts are bigger so each can hold every mission type.

**Planned**

- **Frames and a simple kit:** every pilot starts with the **Breaker**; the **Longshot** and others unlock with Uplink nodes, chosen in the garage before each op. Five slots (Light arm, Heavy arm, Shoulder, Legs, Core) with a starter and one or two alternatives, a heavy arm that plays its own way (the Breaker's melee Strike, the Longshot's Scope cannon), one upgrade track per weapon (Mk II, then Mk III with a mod) and a small three-tier tree ([GDD-D125](../decisions/gdd-decisions.md), [GDD-D126](../decisions/gdd-decisions.md)).
- **The other districts:** the Ministry Core (a sniper on every block; a bigger sniper team at the Uplink) and the Glass Quarter (megacorp drones fire in pairs; a sniper team and a Juggernaut at the Uplink), each with its own streets and enemies ([GDD-D172](../decisions/gdd-decisions.md); their tunings 4 and 5 and their order are **Proposed**).

## Glossary

One word per idea. **Player word** is what screens and Krew comms say (empty when the player never sees it); **Internal** is the name in code and design docs when it differs; **Retired** words are not used in new text. kr0 settled the player words on the Review Desk on 2026-11-20 ([GDD-D151](../decisions/gdd-decisions.md)). The code and UI strings that still disagree are listed in the [terminology audit](../research/2026-11-20-terminology-audit.md).

### From campaign to wave

| Term | Meaning | Player word | Internal | Retired |
| --- | --- | --- | --- | --- |
| Campaign | Everything one save holds: ops taken, bank, parts, upgrades, vows; carried by the save code. The title starts one with NEW CAMPAIGN | campaign, NEW CAMPAIGN | `Campaign`, `CampaignSave` | NEW CLIMB |
| Op | A district's series of missions: a fixed route of missions and Unknown stops, ending in its Uplink raid; completing it unlocks the next district; one at a time | OP (OP 1 FIRST LIGHT), operation (its long form, kr0 2026-11-30) | `OpFlow`, op id | run ([GDD-D124](../decisions/gdd-decisions.md)) |
| First Light | Op 1's first mission, the onboarding, in the Undercity at tuning 1: training (solo, first run), a hunt of four State cameras and six patrol drones, then three waves in a zone to secure | FIRST LIGHT | op 1, step 0 | |
| Sweep | A replay of a taken op: 60% scrap, no crate | Sweep | `Sweep` | |
| City map | The Krew's map of the planet-sized city and its four districts, opened by the garage's TO METR0NIKS, where ops are picked; Dao's feed sits on it | city map | `CityMapScreen` | Netsight (that is the in-mission map), hub |
| District | One distinct part of the city (Undercity, Foundry Belt, Ministry Core, Glass Quarter, in story order); one op each | district | `DistrictProfile`, district gen | sector (except in "sector condition"), zone, map |
| Mission | One drop into a district, from the drop splash to extract or death; the unit a team plays together | mission, MISSION | `Raid` (code), raid | raid (on screen), run, sortie, job |
| Mission type | What a mission asks: **First Light** (break the cameras and patrol drones, then secure a zone through three waves), **Liberation** (hold a zone through five waves), **Uplink raid** (splice the relays, hack the Uplink, kill the boss), **Convoy** (escort the truck) or **Sabotage** (charges at guarded sites) ([GDD-D129](../decisions/gdd-decisions.md), names [GDD-D151](../decisions/gdd-decisions.md)) | Liberation, Uplink raid, Convoy, Sabotage | raid kind, `MissionHud`, `MissionTune`; `Strike*` in code until renamed | raid type, Strike (as a mission), demolition |
| Quest | Not a game term: nothing in play is a quest. Story text may use it for Krew asks later | | `content/text` quest lines | quest (in play UI) |
| Wave | One group of State units in First Light (three) or a Liberation (five), round its zone. An Uplink raid, a Convoy and a Sabotage have no waves | WAVE (First Light and Liberation only) | `Wave` | round |
| Uplink | The State's comms tower in each district; its terminal starts the boss stage and the zone ([LORE-D8](../decisions/lore-decisions.md)) | UPLINK (Upl1nk as styling) | `Uplink`, uplink terminal | Crown |
| Uplink node | The same tower seen from the campaign: taking a district's Uplink node is what completing its op means; it unlocks districts and frames. A design word: the player reads UPLINK TAKEN and KREW-HELD | UPLINK TAKEN, KREW-HELD | `CreditNode`, `place.extraction-point` | Uplink Crown, Crown ([LORE-D7](../decisions/lore-decisions.md)) |
| Zone | The 55 m ring round the Uplink that must be held while it charges; in a Liberation, the 25 m block held through the waves | zone (HOLD THE ZONE, HOLD THE BLOCK) | zone, `Charge` | extraction point (lore id only) |
| Extract | Leaving the district at the end of a mission; banks the scrap you carry. Any one pilot extracting is a success for the team | EXTRACT, EXTRACTED | `Extract` | evac, exfil |
| Unknown stop | A step in an op's route that is not a mission; a Chapel, Night Bazaar or Meet the Defector, shown on arrival | ?, UNKNOWN | `StepKind.Unknown`, `StopType` | rest stop, known stop |
| Chapel | The Unknown stop with free repair and one vow from three of five | CHAPEL | `StopType.Chapel`, `SafehouseScreen` | Safehouse |
| Night Bazaar (stop) | The Unknown stop at a black-market stall: one exotic weapon at 75% of its garage price, and repair. A market under the El, not a district | NIGHT BAZAAR | `StopType.Bazaar` | Bazaar stall |
| Meet the Defector | The Unknown stop where a State officer sells Expunge records or Stolen plans | THE DEFECTOR | `StopType.Defector` | |
| Stolen plans | The Defector's deal that marks a State unit type with a weak point for the rest of the op and adds 1,250 points to this op's Alert Level | STOLEN PLANS | | St0len OEM Plans, Flagged |
| Expunge records | The Defector's deal that takes 1,000 points off this op's Alert Level, never below 0 | EXPUNGE RECORDS | | Wipe the file |
| Garage | The Krew's garage between missions: buying, refits, upgrades; TO METR0NIKS opens the city map | garage, KREW GARAGE | `GarageScreen` | Chop Shop ([LORE-D7](../decisions/lore-decisions.md)), hub, base |
| Op tuning | The hidden difficulty step a mission plays at, 1 to 5: its op's, or the climb's step; never shown | | `Alert`, `Level`, `OpStamp.Alert` | alert (as this number), RAID LEVEL, tier |
| Alert Level | The State's background pressure clock for one op: fresh when the op starts, rising only in its missions, gone when it ends; level 1 at 300 points, then one every 750, with no top | ALERT LEVEL (ALERT LEVEL 3; the report's +N ALERT) | `Crackdown` | Crackdown, tier, heat (that is the mech's) |
| Climb | The old loop the ops replace: steps 1 to 5 until a death or a win. Only co-op with no op in progress and the dev console still play it | CLIMB COMPLETE (co-op only) | `Climb`, `Level` | run, NEW CLIMB |
| Pilot | A player in a mech | pilot | `Mech` slot, pilot index | player (in UI text) |
| Mech | The machine a pilot drives | mech | `Mech` | robot, suit |
| Frame | A mech's body type, picked in the garage: Breaker first, Longshot next (Planned, [GDD-D125](../decisions/gdd-decisions.md)) | frame (BREAKER, LONGSHOT) | `Frame` | chassis |
| Krew | The player's faction and its people (Dao, Dz33, Spooky J, the pilots) | Krew, KREW | `faction.crew` | Crew (as the faction's name) |
| Team | The pilots in one mission or co-op room | team | room, `Mechs` | crew |
| The State | The government and its forces; its units are red | THE STATE | `faction.government` | government, police (as a faction) |
| Seed | The number that decides a mission's random draws | seed | `Seed` | |
| Save code | The code that carries a campaign; there are no disk saves | SAVE CODE | `CampaignCode` | password |

### In a mission

| Term | Meaning |
| --- | --- |
| ATB | The heavy weapon's charge bar (internal; the player sees the bar) |
| Band | One of the district's five height stages, from the slums to the podium |
| Bandwidth | Netsight's casting meter, 0 to 100 per pilot, 50 at the start of a mission |
| Banked scrap | Scrap kept between missions, spent in the garage; the bank |
| Blackout | The Netsight power that shuts off every enemy in a circle |
| Bulwark | The State walker behind a riot shield |
| Camping | Staying within 14 m of one spot for 5 s; drones surround and walkers sprint at a camping pilot |
| Charge | The zone filling from 0 to 100% once the Uplink boss lands; Extract also needs the boss dead. Not the heavy weapon's charge (ATB) or Sabotage's explosive charges |
| Checkpoint | One of the Convoy's three major stops (the furnace gate, the held stop after the barricade, the dock) that end its acts; a chapter end, never a restart point (Planned, [GDD-D169](../decisions/gdd-decisions.md)) |
| Chunk | A group of blocks that breaks as one |
| Clamp | A clamper walker's clamp bolted to the Convoy truck: it stops the truck until shot off |
| Collection | A pilot's Posters, Monsters and Vows: the propaganda cuts torn (14), the monsters killed (7), and the vows (10) and chapel arts seen, shown on the Collection screen |
| Combo | The ×1 to ×4 counter raised by Perfects |
| Decoy | The Netsight power, a hologram that draws enemies away |
| Elite | The Riot Captain: the walkers' officer, a torso on a four-legged ram base, with double health; carries the salvage crate (its Netsight icon is a crown, which is only an icon) |
| Energy cell | A power cell off the Convoy route, carried to the truck to refill its shield generator (Planned, [GDD-D169](../decisions/gdd-decisions.md)) |
| Field repair | The pod that restores 40% armour |
| Junction box | The Krew box spliced in First Light's training: a relay's hold, with no guards, counted as no relay |
| Firewall clock | The Convoy's race clock, FIREWALL on screen: the time until the Krew loses the hacked truck's firewall; cleared stops add time, and the State fires its kill switch if overtime fails; separate from the Alert Level |
| Juggernaut | The State's boss walker that answers the Undercity's Uplink at the hack; shoulder-bashes a mech that stays close too long |
| LIBERATED | A First Light won (the zone full, wave 3 ended) or a Liberation won (the zone full, wave 5 ended and every State camera down); pays a bounty and opens the Extract |
| Lockout | The 3 s after heat reaches 100 |
| Mk I, II, III | A weapon's, power's or Trace's upgrade level (not the reactors' Mk1 to Mk3, which are parts) |
| Netsight | The Krew's hack of the district grid: a hologram map (M) and a vision of the street (Tab), where powers are cast |
| Netsight powers | Blackout, Decoy and Supply; Trace is not one |
| New poster | A propaganda cut the pilot has not collected; pays 10 once |
| Overclock | The pod that speeds up your attacks for 15 s |
| Overtime | The Convoy after its clock hits 0:00: it goes on while a living pilot holds the truck or the stop, for at most 60 s |
| Pack | A mech's hunting walkers: one leads, the rest flank, and they lurk out of sight from a mech up on a roof |
| Patrol | The Alert Level's units: they hunt the mechs, are not part of any wave and pay half scrap |
| Objective strip | The one line and one readout at the top centre of the mission HUD |
| Ping | The team marker on the middle mouse button; changes nothing in play |
| Pod | A one-use boost that drops during a wave or a splice response; a race with the enemy |
| Relay | A splice point placed by hand on a map (exactly 3 a map), held by a small guard site; the Uplink terminal opens once the Krew splices all 3 |
| Relink spike | The Night Bazaar chip that stands a downed solo mech up once; one carried, 50 scrap ([GDD-D162](../decisions/gdd-decisions.md), [GDD-D240](../decisions/gdd-decisions.md); co-op Planned) |
| Revive | None: a downed mech stays down ([GDD-D152](../decisions/gdd-decisions.md)), except by a solo pilot's Relink spike ([GDD-D240](../decisions/gdd-decisions.md); in co-op Planned, [GDD-D162](../decisions/gdd-decisions.md)) |
| Salvage crate | The Elite's crate: one random part or Netsight unlock |
| Sector condition | A rule change for the whole mission; off for now |
| Shield generator | The Convoy truck's Krew-built shield; starting it trips the State's alarms, and it runs on energy (Planned, [GDD-D169](../decisions/gdd-decisions.md)) |
| Splice response | The roster a relay splice lands in an Uplink raid: full scrap, two pods, marked when few are left, never counted, never waited on |
| Span | The stretch of overpass deck between two pillars |
| Stagger | The second after a Perfect when an enemy can't act and takes more damage |
| State camera | A State security camera: two watch each vault, three watch a Liberation's zone and must all be down for LIBERATED; one hit breaks one |
| State vault | A State scrap stash off the route, watched by two cameras; breaching it calls a response squad |
| Stream | The Uplink raid's steady flow of State groups from the drop to the hack, bought by a director whose credits grow with the Alert Level; half scrap |
| Strike | The Breaker's planned melee heavy arm; the only Strike (the mission type is Sabotage, [GDD-D151](../decisions/gdd-decisions.md)) |
| Synergy lane | A part's play style: Heat, Timing, City, Swarm or Netsight |
| Tandem | Two pilots' Perfects chained on one enemy |
| Timing ring | The ring that grades a heavy shot Perfect, Good or Miss |
| Torn | A pilot's all-time count of boards torn down; a count only |
| Trace | The default Netsight cast on R (not a power) that reveals mobs, cameras, vaults and pods within 80 m |
| Training | First Light's five opening beats (move, jet and dash, shoot, heavy, hold E), once, solo |
| Trickle | Enemies that keep coming while the Uplink zone charges; half scrap |
| Turret | A State gun on the Convoy route; a pilot can hack it to fight for the Krew until it breaks (Planned, [GDD-D169](../decisions/gdd-decisions.md)) |
| Twist | A one-off change to where you drop in or who joins a wave; off for now |
| Vow | A Chapel choice that changes some of the game's numbers for the rest of the campaign |
| Warden | The Foundry Belt's Uplink boss: a crab-hulled command walker with two riders, legs to break and a barrage |
| Wear | Durability damage on a part, cut on repair |

## Links

- [Decision history](../decisions/gdd-decisions.md), [proposals](proposals.md), [open questions](open-questions.md), [backlog](backlog.md)
- [Hardlight build spec](prototypes/hardlight.md) and [technical design](prototypes/hardlight-tdd.md), [general TDD](tdd.md)
- [Level design](level-design.md), [city planning](city-planning.md), [tuning history](../tuning-runs/README.md)
- [Lore bible](../lore/bible.md), [art bible](../art/bible.md)
- Earlier versions: [archive/gdd-2026-11-15.md](../archive/gdd-2026-11-15.md) (the last general-rules GDD), [legacy/voxel-gdd.md](legacy/voxel-gdd.md) (the frozen voxel game)
