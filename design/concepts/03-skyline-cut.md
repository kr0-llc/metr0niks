# Concept 3: Skyline Cut (2.5D side-on)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

![Key art: 03-skyline-cut](../../art/concepts/03-skyline-cut.jpg)

*Key art from Scenario (Gemini 3.1), a mood image only: not a Unity render and not canon.*

## Pitch

A side-on mech action game that climbs and cuts through cross-sections of the city's megastructures, one floor and one tower at a time. Fully 3D scenes, played on a 2D plane, with the depth used for spectacle, cover and background threats.

## View and camera

- Side view with a perspective camera, slightly low and tilted, so buildings have depth and the mech casts real shadows.
- Play happens on one main plane, with two side lanes (foreground and background) that the mech can step into at doors and gaps, for cover and for flanking. Shots stay in their lane; an aimed shot at something in another lane (a gunship outside the window) is a separate lock-on shot that crosses lanes.
- The camera pulls back for big rooms and bosses, and leans toward the aim point like the GDD's camera.
- Buildings render as cutaway cross-sections: you see into each floor like a doll's house.

## Fantasy

A cyberpunk action film shot from the side: a mech crashing through floors, wall after wall, with the whole skyline burning behind.

## Core loop

- **Second to second:** run, jump-jet, dash, aim freely with the mouse, fire the light gun, release the heavy arm on the beat.
- **Minute to minute:** each floor is a puzzle-fight: drop the floor above onto a squad, cut a support so a section falls, hack a lift to the next level.
- **Run (20 to 30 min):** climb or descend one megastructure (a tower, an arcology, a dam) to a boss at the end, then ride out (the extraction is a chase down through the floors you broke).
- **Campaign:** a hand-built map of towers in sequence, with optional side towers for parts. Death sends you back to the hideout, keeping the garage.

## Hacking

Hacking runs through the building: every floor has a junction box. Spike it and you get a cutaway "schematic" of the floor with its lifts, doors, sprinklers, gas lines and supports drawn in. You can trip one system per box: flood a floor, cut the lights, slam a fire door, overload a gas line into a blast.

## Co-op

Two players on the same screen or online, side by side on the plane. Shared camera with a soft leash (Contra and Broforce-style). A downed partner is carried out by the other mech.

## Mech building

Six slots stay. Side-on play makes some parts obviously different: legs decide jump height and wall-clinging, shoulder parts decide what you can do in the air. Every part shows on the silhouette, which is very readable from the side.

## The city

The building is the level, and the level breaks. Floors and walls are pre-fractured; supports follow the GDD's rule (lose the pillar, the floor above sags and falls). A collapse can open a shortcut, block a corridor or drop the boss into the floor below.

## Enemies

Security drones that come through the windows, turret nests, police mechs on the floor above that shoot down through it, gunships hovering outside in the background lane, and a building boss (a security core, a maintenance mech the size of the elevator shaft).

## Solo story mode

Solo is the natural mode: a chaptered campaign, one tower per chapter, with short side-view cutscenes, crew radio and interiors that tell the story. Co-op is drop-in on the same towers, at any point, with the camera leash keeping both mechs in shot.

## If hacking is only the look

Junction boxes become **physical**: shoot the gas line to make a blast, break the sprinkler main to flood a floor, cut a lift cable to drop the car on a squad. The building is still the weapon; you read it with your eyes instead of a schematic.

## What Unity's renderer is doing

- **A real 3D city behind the play plane:** the far skyline is full geometry with **GPU Resident Drawer** and **LOD**, so parallax and lighting are real, not painted layers.
- **Light shafts and haze** through windows and dust (a custom Render Graph renderer feature, since URP has no built-in volumetric fog).
- **Forward+** for neon signage on every floor of the cross-section.
- **Shadows from the side:** the mech's shadow thrown across rooms by searchlights from passing gunships.
- **VFX Graph** (a package to add) for glass curtains shattering, sparks, falling debris and rain outside.
- **Screen-space ambient occlusion** to keep the cutaway rooms readable and grounded.

## Art direction

High contrast and graphic: black silhouettes against neon and searchlights, interiors that each tell a small story (an office, a server farm, a luxury penthouse). Bright pink for the crew's tags spray-painted on walls you pass.

## Story hooks

- **[Story]** Each tower is a chapter; kr0's story can name them and set the order.
- **[Story]** Interiors are environmental storytelling: what the government hides on each floor.
- **[Story]** Boss intros as short Timeline cutscenes in the side view.

## Keeps and changes from the GDD

kr0: no rule is sacred. This says what each GDD pillar became, so the six can be compared.

| GDD pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept; legs and shoulders change your moveset |
| The city is a weapon | Kept, in cross-section, where it reads best |
| Hit on the beat (the timing ring) | Kept |
| Scrap only counts if you get out | Kept, with the chase down through the broken floors as the extraction; a sealed vault floor is the optional push for more |
| Lose the run, keep the garage | Changed: a failed tower loses its haul; the campaign doesn't reset |

## Risks and limits

- Hand-built towers mean real level design work per tower; a procedural "floor kit" would cut this but needs its own design.
- Nearest games: Broforce and Contra for co-op side-on action, Metal Slug for mechs. The difference is buildings that come down floor by floor under the support rule.
- Destruction is pre-fractured, so the support rule is authored per floor kit (backlog item 10).
- Readability: background lanes and effects must not hide shots in the play plane.

## First playable slice

One tower of five floors, one mech, two weapons, junction box hacks, three enemies, one floor collapse and a boss at the top. The most self-contained slice of the six.
