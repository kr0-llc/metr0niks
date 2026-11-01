# Concept 6: Cold Boot (tactical, cinematic camera)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

![Key art: 06-cold-boot](../../art/concepts/06-cold-boot.jpg)

*Key art from Scenario (Gemini 3.1), a mood image only: not a Unity render and not canon.*

## Pitch

A squad tactics game about a hacker crew running a small team of mechs, played on a tabletop-like 3D view of a city block that cuts to cinematic close-ups when shots land. The GDD's "hit on the beat" becomes the heart of a slower, more thoughtful game.

## View and camera

- **Planning view:** a free orbit camera over a diorama-like block, tilted down, with a tilt-shift depth of field that makes the city read like a model. Zoom from the whole block to one street.
- **Action cam:** when an order resolves, the camera cuts to a short cinematic shot (over the shoulder of the firing mech, a low angle on the collapse), then back. Players can turn it off or speed it up.
- **Hack view:** a toggle that draws the block's network over the diorama.

## Fantasy

The crew's planner with a war table and three stolen mechs: you read the block, set the trap and watch it spring.

## Core loop

- **Time:** real time with pause, no turns. Each mech has an ATB bar (the GDD's) that fills in real time; when it fills, time slows to 20% and you pick an order: move, fire, hack, brace. Heavy orders play the timing ring in that slowed time; release it on the mark for a Perfect, so skill still counts in a tactics game. The action cam runs after the release, in frozen time.
- **Mission (15 to 30 min):** take a block: reach a target, hold a node, rescue a crew member, extract before the government's response arrives.
- **Campaign:** a city map with a strategic layer: districts, the government's alert, the crew's safehouses. Mechs that are lost in a mission are wrecks you can salvage, not gone forever; pilots can be injured and sit out. An optional Ironman setting makes losses permanent.

## Hacking

A third action type for every mech, plus a dedicated hacker unit that can't fight but can take over drones, turn off cameras (fog of war), and open the block's systems. One mission type ("ghost runs") can be finished by hacking alone; in the rest the mechs do the work.

## Co-op

Each player commands one or two mechs on the same map, with shared pauses (either player can pause; a short vote to resume) or a "no pause, slow time only" setting for online play.

## Mech building

The GDD's six-slot mechs, three to four in the squad. Tradeoffs become squad tradeoffs: one heavy breaker, one fast flanker, one hacker support. Pilots have traits (a story slot).

## The city

The diorama view makes destruction readable at a glance: load lines, weak pillars, gas lines. Collapses are planned plays: break a pillar now, and the span falls on the patrol that its intent timer says will be under it in 4 s. This is the concept where "the city is a weapon" is most deliberate.

## Enemies

Government security squads with their own ATB and visible intent on a timer: each enemy shows its next action and a countdown ("fires in 3 s"), in the spirit of Into the Breach, drones, turrets, and armoured walkers. Bosses are set pieces: a fortified checkpoint, a riot walker, a gunship.

## Solo story mode

Solo is the main mode: named pilots, briefings in the hideout, injuries and relationships, a strategic map whose events come from kr0's story. Co-op splits the squad between two players on the same missions, with time slowing only when both agree.

## If hacking is only the look

The hacker unit becomes a **recon engineer**: drones that scout (fog of war), mines and a demolition kit to pre-weaken pillars. Missions solved by hacking become stealth demolitions.

## What Unity's renderer is doing

- **Tilt-shift and a miniature look** on the planning view: Bokeh depth of field gets close on a tilted camera, but a custom full-screen pass for a true screen-band blur is likely needed (the Unity prototype found the stock effect weak).
- **Cinemachine** (a package to add) and **Timeline** for the action cam: shots chosen from a library by the type of order, cut together at runtime.
- **APV and baked lighting** for the indestructible shell of the diorama, which can afford high-quality light since the camera moves slowly; destructible pieces are lit as dynamic objects so a fallen span leaves no baked shadow.
- **Shader Graph** overlays: movement ranges, lines of fire, a holographic network layer, red footprints for collapses.
- **Decals and VFX Graph** (a package to add) for scars, smoke and debris that stay on the diorama all mission.

## Art direction

A war table come alive: the planning view looks like a painted model with soft lighting and miniature depth of field; the action cam looks like a film. The crew's colours (pink and cyan) mark everything that's yours.

## Story hooks

- **[Story]** Named pilots and hackers with traits, injuries and relationships; this concept carries the most story of the six.
- **[Story]** Briefings and debriefings in the hideout between missions.
- **[Story]** A strategic layer whose events can come straight from kr0's plot.

## Keeps and changes from the GDD

kr0: no rule is sacred. This says what each GDD pillar became, so the six can be compared.

| GDD pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept, at the squad level |
| The city is a weapon | Kept, and the most deliberate |
| Hit on the beat (the timing ring) | Changed: real time with pause; the ring is kept for heavy orders |
| Scrap only counts if you get out | Kept |
| Lose the run, keep the garage | Changed: lost mechs become salvage; Ironman makes losses permanent |

## Risks and limits

- Nearest games: Into the Breach, XCOM and Valkyria Chronicles. The difference is the timing ring inside tactics and a city that comes down on cue.
- The furthest from the GDD's action game; a different audience.
- Tactics games need a lot of content variety (maps, enemy types, missions) to stay fresh.
- The action cam is easy to make and hard to make good.

## First playable slice

One block, three mechs and one hacker unit, two enemy squads with visible intent, one collapse play, the timing ring on heavy orders, one action cam set and a single extract objective.
