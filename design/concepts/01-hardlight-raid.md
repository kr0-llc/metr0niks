# Concept 1: Hardlight Raid (third person)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

![Key art: 01-hardlight-raid](../../art/concepts/01-hardlight-raid.jpg)

*Key art from Scenario (Gemini 3.1), a mood image only: not a Unity render and not canon.*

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
- **Raid (15 to 25 min):** break in loud or quiet (quiet means shutting cameras and turrets down before they call it in, which delays the lockdown), reach the vault (a data core, a prisoner, a prototype part), then extract to a drop zone while the lockdown escalates in stages.
- **Campaign:** a district map of the city. Each raid cuts one government system (power, surveillance, transit) and changes the next raids. Losing a raid loses the haul, never the garage.

## Hacking

Hacking is a gun you aim. A **spike** launcher on the shoulder fires a dart into a turret, a drone, a door or a billboard. While the dart is attached, a short timed input (the same timing ring as the heavy weapon) takes it over for a few seconds: turrets switch sides, drones go dark, doors seal behind you, billboards flash and blind enemy optics. Bigger systems need a hold: stay near the node for a few seconds while it uploads. Solo, you drop a deployable turret that covers you; in co-op, your partner does.

## Co-op

Two players (four is a stretch goal). Roles come from the build, not a class: a heavy frame that holds a node, a fast frame that runs spikes. Revive is a cable tow: drag your downed partner's mech to a power line to reboot it.

## Mech building

Keeps the GDD's six slots and the "every part is a tradeoff" rule. Third person adds visibility: every part is a visible mesh with its own silhouette, so swapping a shoulder changes the outline you see for the whole raid. Weight changes the camera's sway and the footstep shake.

## The city

The city is still a weapon, but in full 3D: walkways, glass atriums, gantry cranes, tram lines. Destruction is chunked meshes (pre-fractured), not voxels, so it can look photographic. Collapses still warn (creak and a red ground decal) before they land.

## Enemies

Government security in tiers: riot drones, armoured police walkers, a sniper on a rooftop pad, "Enforcer" mechs that are mirror images of yours, and a district boss per block (a tower-mounted cannon, a riot-control walker, a gunship).

## Solo story mode

The campaign is played solo first: a chain of raids with a named pilot, a voiced crew on the radio between and during raids, and set pieces scripted into each district (a chase through a collapsing atrium, a rooftop duel with a rival Enforcer). Co-op plays the same raids with a friend dropping in as a second crew pilot, plus replayable contract raids that carry no story. **[Story]** carries the most weight here.

## If hacking is only the look

kr0 meant "hacker" as the crew's aesthetic. Without hacking as a verb, the spike launcher becomes a **harpoon**: pull a turret off its mount, yank a drone down, tear a door off. The crew's hacker identity lives in the look: graffiti tags on mechs, glitching UI, crew radio, and a mech that looks stolen and rewired.

## What Unity's renderer is doing

- **Forward+ rendering** for many real lights near the mech (muzzle flashes, street lamps, the spike's glow) without the forward path's per-object light limit; distant signage is emissive with bloom, since Forward+ has a per-camera cap on visible lights.
- **GPU Resident Drawer and GPU occlusion culling** to draw dense blocks of repeated props (railings, AC units, signs) cheaply, and skip what towers hide.
- **Adaptive Probe Volumes** with lighting scenarios: one baked set for "power on" and one for "power cut", blended when the crew kills a substation. APV bakes only the indestructible shell (the towers, the street); anything that can fall is lit as a dynamic object, so a fallen walkway leaves no baked shadow behind.
- **URP decals** for wet streets, scorch marks, bullet holes and the collapse warning footprint.
- **VFX Graph** (a package to add) for sparks, glass shatter, rain and the spike's data streams.
- **Post-processing:** bloom, tonemapping, screen-space lens flare, motion blur on boosts, depth of field when aiming down sights.
- **STP upscaling** to hold frame rate at 1440p and above.

## Art direction

Wet night streets, sodium orange from the government's lamps against the crew's cyan and the brand pink (`#ff4f9a`). Mechs are scrapyard builds: hand-painted tags, mismatched armour panels, exposed cabling.

## Story hooks

- **[Story]** Who the crew is, why they steal mechs, and what the first raid takes.
- **[Story]** What each district's vault holds; the campaign map can be ordered by kr0's plot.
- **[Story]** Enforcer pilots as named rivals who return across raids.

## Keeps and changes from the GDD

kr0: no rule is sacred. This says what each GDD pillar became, so the six can be compared.

| GDD pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept, and made visible on the silhouette |
| The city is a weapon | Kept, in 3D, with pre-fractured pieces instead of voxels |
| Hit on the beat (the timing ring) | Kept: the ring sits around the crosshair, and spikes use it too |
| Scrap only counts if you get out | Kept: the haul banks at extraction. The lockdown stages are the push-your-luck: stay for the vault's second room while the streets seal |
| Lose the run, keep the garage | Changed: a failed raid loses the haul, but the campaign never resets. A roguelite "Blackout run" mode could bring the reset back |

## Risks and limits

- Nearest games: Armored Core VI and MechWarrior 5. The difference has to be the heist structure and the demolition; neither of those games lets you bring a district down on the enemy.
- Destruction moves from the GDD's voxels to pre-fractured meshes, so the support rule becomes hand-authored per building (backlog item 10). The sim must own which piece falls, or co-op will disagree about collapses.
- Pre-fractured 3D destruction is far more art work per building than voxels.
- Online co-op with physics-heavy destruction needs the host to own the collapse state (TDD work).

## First playable slice

One block (street plus one raised walkway), one mech, minigun and pile-bunker, spikes on turrets, two enemy types, one collapse, extract. About two weeks of focused work with Claude driving the Editor.
