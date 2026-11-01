# Concept 2: Twin Seat (first-person cockpit)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

## Pitch

Two people, one mech. The pilot sits up front and fights through the canopy; the hacker sits behind on a rack of screens and fights the network. Neither can win alone, and the cockpit is the whole interface.

## View and camera

- First person from inside the cockpit for both players, each in their own seat.
- **Pilot seat:** a wide canopy view of the street, with the mech's arms in the lower corners. All readouts are diegetic: gauges, a heat needle, the ATB bar as a filling capacitor tube, the timing ring projected on the canopy glass.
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

The hacker's whole job. The network map is the same city as the street view, drawn as a wireframe of nodes and links. Hacks are short puzzles under time pressure: trace a path, match a pulse to the beat, hold a lock while the government's counter-intrusion "ICE" climbs back. Good hacks pay the pilot directly: an enemy's shield drops, a turret switches sides, the heavy weapon's ATB fills faster from rerouted power.

The **reactor is shared**: power the hacker spends on the network is power the pilot can't spend on guns. That is the GDD's tradeoff pillar turned into a conversation.

## Co-op

Built for two. Solo play gives the empty seat to an AI co-pilot with simple voice orders (a backlog item, not the first slice). Four players means two mechs, each with two seats.

## Mech building

Six slots stay. A seventh, the **deck**, is the hacker's hardware: more screens, faster traces, stronger ICE breakers, each with weight and heat like any part. Cockpit cosmetics (dashboard toys, stickers, seat covers) are a natural reward track.

## The city

Seen from 6 m up through glass, the city is huge. Destruction is local and readable from the seat: a pillar you shoot is right there. Collapses are felt more than seen: the cockpit shakes, dust rolls over the canopy, the hacker's camera feed shows the span falling.

## Enemies

Riot drones that cling to the canopy (the hacker has to shake them off with a power surge), police walkers, armoured transports, and enemy hackers that try to take over your mech's systems: lights flicker, controls lag, and the hacker has to fight them off.

## What Unity's renderer is doing

- **Camera stacking:** a cockpit overlay camera on top of the world camera, so the cockpit never clips into walls and can use its own field of view and lighting.
- **Render textures** for the hacker's monitors, showing live feeds from cameras on the mech and the city; **Rendering Layers** decide what each feed sees (the network view sees only node meshes).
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

| Pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept, plus the shared reactor between the two seats |
| The city is a weapon | Kept, but seen from inside; the hacker can also weaponise systems |
| Drive in real time, hit on the beat | Kept for the pilot; the hacker's puzzles share the beat |
| Scrap only counts if you get out | Kept |
| Lose the run, keep the garage | Kept |

## Risks and limits

- Asymmetric roles mean solo play needs a good AI partner, or the game is co-op only. That is a big product decision (see the questions in the overview).
- First-person mechs can feel slow and claustrophobic; motion sickness needs care (no camera roll, a stable horizon option).
- Two very different UIs to build and test.

## First playable slice

One mech, both seats, one street with three hackable nodes, two enemy types, the shared reactor and a short mission. Playable in hot-seat split screen before online.
