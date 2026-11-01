# Concept 6: Cold Boot (tactical, cinematic camera)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

## Pitch

A squad tactics game about a hacker crew running a small team of mechs, played on a tabletop-like 3D view of a city block that cuts to cinematic close-ups when shots land. The GDD's "hit on the beat" becomes the heart of a slower, more thoughtful game.

## View and camera

- **Planning view:** a free orbit camera over a diorama-like block, tilted down, with a tilt-shift depth of field that makes the city read like a model. Zoom from the whole block to one street.
- **Action cam:** when an order resolves, the camera cuts to a short cinematic shot (over the shoulder of the firing mech, a low angle on the collapse), then back. Players can turn it off or speed it up.
- **Hack view:** a toggle that draws the block's network over the diorama.

## Fantasy

The crew's planner with a war table and three stolen mechs: you read the block, set the trap and watch it spring.

## Core loop

- **Turn:** real time with pause. Each mech has an ATB bar (the GDD's) that fills in real time; when it fills, time slows and you pick an order: move, fire, hack, brace. Heavy orders play a timing ring that you release on the beat for a Perfect, so skill still counts in a tactics game.
- **Mission (15 to 30 min):** take a block: reach a target, hold a node, rescue a crew member, extract before the government's response arrives.
- **Campaign:** a city map with a strategic layer: districts, the government's alert, the crew's safehouses. Mechs that are lost in a mission are wrecks you can salvage, not gone forever; pilots can be injured and sit out.

## Hacking

A third action type for every mech, plus a dedicated hacker unit that can't fight but can take over drones, turn off cameras (fog of war), and open the block's systems. Some missions are solved entirely by hacking.

## Co-op

Each player commands one or two mechs on the same map, with shared pauses (either player can pause; a short vote to resume) or a "no pause, slow time only" setting for online play.

## Mech building

The GDD's six-slot mechs, three to four in the squad. Tradeoffs become squad tradeoffs: one heavy breaker, one fast flanker, one hacker support. Pilots have traits (a story slot).

## The city

The diorama view makes destruction readable at a glance: load lines, weak pillars, gas lines. Collapses are planned plays: break a pillar now, the span falls on the patrol next turn. This is the concept where "the city is a weapon" is most deliberate.

## Enemies

Government security squads with their own ATB and visible intent (you can see what they plan to do next turn, as in Into the Breach), drones, turrets, and armoured walkers. Bosses are set pieces: a fortified checkpoint, a riot walker, a gunship.

## What Unity's renderer is doing

- **Tilt-shift depth of field and a miniature look** on the planning view (Bokeh depth of field with a tuned focus band).
- **Cinemachine** (a package to add) and **Timeline** for the action cam: shots chosen from a library by the type of order, cut together at runtime.
- **APV and baked lighting** for a beautifully lit, static diorama that can afford high-quality light, since the camera moves slowly.
- **Shader Graph** overlays: movement ranges, lines of fire, a holographic network layer, red footprints for collapses.
- **Decals and VFX Graph** for scars, smoke and debris that stay on the diorama all mission.

## Art direction

A war table come alive: the planning view looks like a painted model with soft lighting and miniature depth of field; the action cam looks like a film. The crew's colours (pink and cyan) mark everything that's yours.

## Story hooks

- **[Story]** Named pilots and hackers with traits, injuries and relationships; this concept carries the most story of the six.
- **[Story]** Briefings and debriefings in the hideout between missions.
- **[Story]** A strategic layer whose events can come straight from kr0's plot.

## Keeps and changes from the GDD

| Pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept, at the squad level |
| The city is a weapon | Kept, and the most deliberate |
| Drive in real time, hit on the beat | Changed: real time with pause, the beat kept for heavy orders |
| Scrap only counts if you get out | Kept |
| Lose the run, keep the garage | Changed: lost mechs become salvage, the roguelite reset is optional |

## Risks and limits

- The furthest from the GDD's action game; a different audience.
- Tactics games need a lot of content variety (maps, enemy types, missions) to stay fresh.
- The action cam is easy to make and hard to make good.

## First playable slice

One block, three mechs and one hacker unit, two enemy squads with visible intent, one collapse play, the timing ring on heavy orders, one action cam set and a single extract objective.
