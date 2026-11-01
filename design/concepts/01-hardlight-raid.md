# Concept 1: Hardlight Raid (third person)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

## Pitch

Over-the-shoulder co-op mech raids into one vertical government district at a time. You hack your way in, tear the block apart, grab the payload and get out before the lockdown seals the streets. Think a heist that ends in a demolition.

## View and camera

- Third person, camera over the right shoulder of a 6 to 8 m mech, pulled back far enough to see the legs and the street.
- Aim-down-sights swaps to a tighter shoulder and a scope overlay for the rail weapons; the camera never goes inside the cockpit.
- Vertical play is the point: districts are stacked (street, transit deck, plaza, rooftop gardens), and jump-jets and grapples move you between them. The camera pitches freely, unlike the GDD's fixed dimetric view.
- Collisions pull the camera in instead of clipping into a wall, with a short fade on anything between the camera and the mech (the GDD's cutaway, done with a dither shader).

## Fantasy

You are a pilot in a stolen war machine, small next to the towers and huge next to the riot police. The scale contrast is the hook: a mech that looks heavy, sounds heavy and leaves craters.

## Core loop

- **Second to second:** strafe, boost, shoot the light gun; charge the heavy arm and release on the beat (the GDD's timing ring, drawn as a ring around the crosshair).
- **Minute to minute:** spike a node (see Hacking), turn its turrets on its owners, bring a walkway down on a patrol, push to the next level of the block.
- **Raid (15 to 25 min):** infiltrate, reach the vault (a data core, a prisoner, a prototype part), then extract to a drop zone while the lockdown escalates in stages.
- **Campaign:** a district map of the city. Each raid cuts one government system (power, surveillance, transit) and changes the next raids. Losing a raid loses the haul, never the garage.

## Hacking

Hacking is a gun you aim. A **spike** launcher on the shoulder fires a dart into a turret, a drone, a door or a billboard. While the dart is attached, a short timed input (the same beat rhythm as the heavy weapon) takes it over for a few seconds: turrets switch sides, drones go dark, doors seal behind you, billboards flash and blind enemy optics. Bigger systems need a pilot to hold position near the node while the other covers them.

## Co-op

Two players, with room for four. Roles come from the build, not a class: a heavy frame that holds a node, a fast frame that runs spikes. Revive is a cable tow: drag your downed partner's mech to a power line to reboot it.

## Mech building

Keeps the GDD's six slots and the "every part is a tradeoff" rule. Third person adds visibility: every part is a visible mesh with its own silhouette, so swapping a shoulder changes the outline you see for the whole raid. Weight changes the camera's sway and the footstep shake.

## The city

The city is still a weapon, but in full 3D: walkways, glass atriums, gantry cranes, tram lines. Destruction is chunked meshes (pre-fractured), not voxels, so it can look photographic. Collapses still warn (creak and a red ground decal) before they land.

## Enemies

Government security in tiers: riot drones, armoured police walkers, a sniper on a rooftop pad, "Enforcer" mechs that are mirror images of yours, and a district boss per block (a tower-mounted cannon, a riot-control walker, a gunship).

## What Unity's renderer is doing

- **Forward+ rendering** for hundreds of small neon lights in one view (signage, windows, muzzle flashes) without the forward path's per-object light limit.
- **GPU Resident Drawer and GPU occlusion culling** to draw dense blocks of repeated props (railings, AC units, signs) cheaply, and skip what towers hide.
- **Adaptive Probe Volumes** with lighting scenarios: one baked set for "power on" and one for "power cut", blended when the crew kills a substation.
- **URP decals** for wet streets, scorch marks, bullet holes and the collapse warning footprint.
- **VFX Graph** for sparks, glass shatter, rain and the spike's data streams.
- **Post-processing:** bloom, tonemapping, screen-space lens flare, motion blur on boosts, depth of field when aiming down sights.
- **STP upscaling** to hold frame rate at 1440p and above.

## Art direction

Wet night streets, sodium orange from the government's lamps against the crew's cyan and the brand pink (`#ff4f9a`). Mechs are scrapyard builds: hand-painted tags, mismatched armour panels, exposed cabling.

## Story hooks

- **[Story]** Who the crew is, why they steal mechs, and what the first raid takes.
- **[Story]** What each district's vault holds; the campaign map can be ordered by kr0's plot.
- **[Story]** Enforcer pilots as named rivals who return across raids.

## Keeps and changes from the GDD

| Pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept, and made visible |
| The city is a weapon | Kept, in 3D, with pre-fractured chunks instead of voxels |
| Drive in real time, hit on the beat | Kept: the timing ring around the crosshair, also used for spikes |
| Scrap only counts if you get out | Kept: the haul is banked only at extraction |
| Lose the run, keep the garage | Kept |

## Risks and limits

- Third-person mech shooters are a crowded field; the hacking and the destruction have to carry the difference.
- Pre-fractured 3D destruction is far more art work per building than voxels.
- Online co-op with physics-heavy destruction needs the host to own the collapse state (TDD work).

## First playable slice

One block (street plus one raised walkway), one mech, minigun and pile-bunker, spikes on turrets, two enemy types, one collapse, extract. About two weeks of focused work with Claude driving the Editor.
