# Concept 2: Twin Seat (first-person cockpit)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

![Key art: 02-twin-seat](../../art/concepts/02-twin-seat.jpg)

*Key art from Scenario (Gemini 3.1), a mood image only: not a Unity render and not canon.*

## Pitch

Two people, one mech. The pilot sits up front and fights through the canopy; the hacker sits behind on a rack of screens and fights the network. Neither can win alone, and the cockpit is the whole interface.

## View and camera

- First person from inside the cockpit for both players, each in their own seat.
- **Pilot seat:** the GDD's split control survives. WASD drives the legs, the mouse turns the torso, and the cockpit turns with the torso, so a leg-heading needle on the dash shows which way you are walking. You can back away while looking forward. A wide canopy view of the street, with the mech's arms in the lower corners. All readouts are diegetic: gauges, a heat needle, the ATB bar as a filling capacitor tube, the timing ring projected on the canopy glass.
- **Hacker seat:** three monitors and a keyboard deck. One shows the external cameras, one the city's network as a node map, one the mech's systems. A quick glance up shows the back of the pilot's head and the canopy beyond.
- Head bob and seat shake scale with weight and speed. A hit cracks the canopy glass; the cracks stay until repaired.

## Fantasy

The "two people sweating in a tin can" fantasy from submarine and bomber films, and the cyberpunk console-cowboy fantasy, in one room.

## Core loop

- **Second to second (pilot):** walk, turn the torso, fire the light gun, charge and release the heavy arm on the beat.
- **Second to second (hacker):** read the network map, open doors, blind cameras, reroute power, overclock the reactor, call out threats the pilot can't see.
- **Mission (10 to 20 min):** cross a district to a target (a broadcast tower, a prison transport), then hold out or extract.
- **Campaign:** the crew's hideout is a garage under the city where you build the mech between missions; dying loses the haul, never the garage.

## Hacking

The hacker's whole job. The network map is the same city as the street view, drawn as a wireframe of nodes and links. Hacks are short puzzles under time pressure: trace a path, release a lock on the timing ring, hold a lock while the government's counter-intrusion "ICE" climbs back. Good hacks pay the pilot directly: an enemy's shield drops, a turret switches sides, the heavy weapon's ATB fills faster from rerouted power.

The **reactor is shared**: power the hacker spends on the network is power the pilot can't spend on guns. That is the GDD's tradeoff pillar turned into a conversation.

## Co-op

Built for two. Two players on two PCs (one keyboard and mouse can't be shared). Four players, two mechs with two seats each, is a stretch goal.

## Mech building

Six slots stay. A seventh, the **deck**, is the hacker's hardware: more screens, faster traces, stronger ICE breakers, each with weight and heat like any part. Cockpit cosmetics (dashboard toys, stickers, seat covers) are a natural reward track.

## The city

Seen from 6 m up through glass, the city is huge. Destruction is local and readable from the seat: a pillar you shoot is right there. Collapses are felt more than seen: the cockpit shakes, dust rolls over the canopy, the hacker's camera feed shows the span falling.

## Enemies

Riot drones that cling to the canopy (the hacker has to shake them off with a power surge), police walkers, armoured transports, and enemy hackers that try to take over your mech's systems: lights flicker, controls lag, and the hacker has to fight them off.

## Solo story mode

Solo, you are the pilot and the back seat holds a story character: the crew's hacker, voiced, who runs hacks on their own and takes four quick orders on keys 1 to 4 (open, blind, reroute power, overclock). Their dialogue, mistakes and arguments over the shared reactor are the story. Co-op swaps that character for a friend. This makes Twin Seat the most natural home for a story-led solo mode with a relationship at its centre.

## If hacking is only the look

The back seat becomes the **engineer and gunner**: route reactor power between legs, guns and shields, run a rear turret, put out fires, vent heat by hand. The screens show the same city, now as damage reports and targeting feeds. Still two people in one tin can; the hacker look stays in the crew, the cockpit and the radio.

## What Unity's renderer is doing

- **The cockpit in the base camera**, drawn with its own field of view through a custom pass, so canopy refraction and depth of field can see the street behind the glass (a stacked overlay camera can't sample the world camera's colour or depth). Camera stacking stays an option for the HUD only.
- **Render textures** for the hacker's monitors, showing live feeds from cameras on the mech and the city; each feed camera's **culling mask** decides what it sees (the network view sees only node meshes).
- **Shader Graph** for the canopy: rain streaks, refraction, crack decals, condensation, and the projected timing ring.
- **Emissive materials and bloom** for a dark cockpit lit only by screens and gauges.
- **Depth of field** that racks focus between the glass and the street when the pilot looks at a gauge.
- **Forward+** for the street's neon seen through the glass, and **APV** for consistent lighting inside the cockpit as the mech walks under lit signs.

## Art direction

Close-up industrial: scratched plastic, taped cables, CRT-style monitors with phosphor glow, a hula figure on the dash. Outside, the city is wet, tall and indifferent.

## Story hooks

- **[Story]** The pilot and hacker as characters with a relationship; the cockpit is where their dialogue lives.
- **[Story]** The radio: crew chatter, government broadcasts you can jam or overwrite.
- **[Story]** Enemy hackers as named antagonists who taunt you through your own screens.

## Keeps and changes from the GDD

kr0: no rule is sacred. This says what each GDD pillar became, so the six can be compared.

| GDD pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept, plus a seventh slot (the deck) and the shared reactor between the seats |
| The city is a weapon | Kept, seen from inside; the back seat can also weaponise systems |
| Hit on the beat (the timing ring) | Kept for the pilot; the back seat plays a different game on the same clock |
| Scrap only counts if you get out | Kept |
| Lose the run, keep the garage | Changed: a failed mission loses the haul; the campaign doesn't reset |

## Risks and limits

- Nearest games: MechWarrior 5 for the cockpit, Keep Talking and Nobody Explodes and Sea of Thieves for two people running one machine. The difference is a shared reactor that makes the two roles trade power every few seconds.
- The solo mode needs a written AI partner, which is real work (see Solo story mode).
- First-person mechs can feel slow and claustrophobic; motion sickness needs care (no camera roll, a stable horizon option).
- Two very different UIs to build and test.

## First playable slice

One mech, both seats, one street with three hackable nodes, two enemy types, the shared reactor and a short mission. Playable on two PCs on a LAN before online.
