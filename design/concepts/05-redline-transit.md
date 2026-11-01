# Concept 5: Redline Transit (chase camera, transforming mechs)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

## Pitch

Mechs that fold into fast vehicles. Missions are runs across the city on its highways, tram lines and rooftops: fight on foot at the target, then fold up and race out with the government in pursuit. Speed is the new pillar.

## View and camera

- **Drive mode:** a low chase camera behind the vehicle, with speed lines, a widening field of view and a roll into turns.
- **Walk mode:** third person, as in [Hardlight Raid](01-hardlight-raid.md), for fights at targets.
- **The transform** is a short, interruptible animation: you can fold up mid-jump and land driving, or unfold at speed and skid into a fight.
- Takedowns and big collapses get a brief slow-motion cut from a side angle.

## Fantasy

Transforming robots and street racing in a neon city, with a crew chasing down convoys and escaping blockades.

## Core loop

- **Second to second (drive):** steer, drift, boost, ram, fire a forward gun; time a heavy shot on the beat while driving (a ram or a harpoon).
- **Second to second (walk):** the GDD's combat: light gun, heavy weapon on the beat, collapses.
- **Mission (8 to 15 min):** reach a target fast (a convoy, a data courier, an armoured train), strike, then escape a pursuit that escalates as the alert rises. Extraction is reaching the safehouse or a smuggler's ramp.
- **Campaign:** a city map of routes; each mission opens shortcuts and hideouts for the next.

## Hacking

Hacking the city's traffic: turn lights red for pursuers, open a drawbridge, hijack a police drone to drop spike strips on its own side, reroute a tram into a blockade. Hacks fire with a quick press while driving at a node you pass (traffic towers, billboards, toll gates), so the route is part of the plan.

## Co-op

Two players racing together, with tether perks for staying close (a slipstream boost, a shared shield). Each player has a mech, and a heavy frame can carry a light one on its back, so the light pilot rides as a gunner. Four players works as a convoy.

## Mech building

Six slots, with the legs replaced by a **drive train**: wheels, treads, hover or rotor, each changing both forms (treads make a slow, unstoppable tank and a stable walker). Weight and heat matter twice: once for walking, once for top speed.

## The city

A wide city with real distances: highways on pillars (the GDD's overpass, at speed), tunnels, rooftops linked by ramps. Destruction becomes road blocking: drop a span on the pursuers, shoot a billboard into the road ahead of the convoy.

## Enemies

Police interceptors, armoured trucks, pursuit drones, roadblocks with walkers, gunships, and an armoured train boss you fight on and around while it moves.

## What Unity's renderer is doing

- **Speed:** per-object **motion blur**, a dynamic field of view, chromatic aberration at boost, and a speed-reactive lens distortion.
- **A big city that streams:** **GPU Resident Drawer**, **GPU occlusion culling** and LODs to draw long views down highways full of traffic.
- **Forward+** for streaks of car lights and neon at speed, with **bloom**.
- **Reflective wet roads:** reflection probes plus a planar or screen-space approach on the road material (to verify which works best on URP 6.6).
- **VFX Graph** for sparks off drifting wheels, tyre smoke, debris from rams.
- **STP upscaling** to keep speed smooth, which matters more here than in any other concept.

## Art direction

Night highways, sodium lights, rain, long exposures. The crew's vehicles leave pink light trails. Government vehicles in clean white and blue, built to look clinical.

## Story hooks

- **[Story]** Convoys carry what the government moves in secret: kr0's story picks what.
- **[Story]** The safehouses and the people who run them.
- **[Story]** A rival crew racing you to the same targets.

## Keeps and changes from the GDD

| Pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept, and doubled across both forms |
| The city is a weapon | Kept, focused on blocking roads and bringing down spans |
| Drive in real time, hit on the beat | Kept, extended to driving |
| Scrap only counts if you get out | Kept, with the getaway as the extraction |
| Lose the run, keep the garage | Kept |

## Risks and limits

- Two control schemes (walk and drive) and two physics setups; vehicle handling is its own discipline.
- Large streaming city is the most expensive space to build of the six.
- Online co-op at high speed is harder on networking than walking speed.

## First playable slice

One highway loop with an on-ramp and a tunnel, one transforming mech, a convoy target, a short pursuit with two enemy types, one span to drop and a safehouse to reach.
