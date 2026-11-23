# Convoy hazards and spawn doors: kit-matching art note

Status: **suggestion** from the juicer (Convoy fun round 2, step 5, 2026-11-23; GDD-D195, Proposed). No art generated. For the art-director to spec or drop. The kit thread owns the props (GDD-D194, M5); this note only lists what the views now need from them.

## What is built today (stand-ins in `Runtime/Feel/ConvoyHazardTells.cs`)

- **Trigger:** an amber outline round the trigger box and a pulsing amber diamond over it; red and blinking (2.5 Hz) through the 1.2 s tell; grey once fired.
- **Footprint:** an amber line and a faint fill on each hazard rect within 60 m; in the tell a red square closes on the centre (the countdown) with red lamps on the corners.
- **Pour:** a molten sheet from the trigger into the rect, heat-haze quads over the pool (the pool itself is HazardFx's orange square).
- **Drop:** a gunmetal slab with a hazard band slams into the rect, holds, sinks.
- **Doors:** a red lamp over each door in the band ahead of the truck; a gunmetal shutter with hazard stripes that rolls up and down; a 5 m roof hatch that flips with sparks; a sealed door's shutter stays down.

## Kit-matching ideas (canon references)

1. **Spawn door frame** (set f, ASSET-081; housing set h, ASSET-086, which has the shutter shopfront): a State-issued roller door in the hall wall, symmetric, dark gunmetal (`#3b4048`) with hazard yellow and black bands on the jambs, a red lamp box over the lintel (State red, never pink or cyan). The roll housing as a separate part on top so the view can scroll the shutter's slats (a UV scroll or three slat rows), not a scaled box.
2. **Drone hatch:** a square roof hatch on the hall's roof deck (ASSET-081 roof pieces), split into two leaves on hinges, with a ring of small red lamps round the opening. Two leaves read better from the chase camera than one plate.
3. **Pour props H1, H2a, H2b, H5, H6:** the ladle gantry of ASSET-085 is the model: a ladle on a bracket with an exposed latch box (the trigger) painted hazard yellow, so the thing to shoot is the latch, not the whole ladle. A tipped and empty pose for "spent", with the lip cooled dark.
4. **Drop props H3, H4:** the crane jib of ASSET-097 and a plate bundle on a sling. The trigger is the sling's shackle or the jib's slew brake, again a small yellow box on a dark frame. A fallen pose (the jib down across the rect) for "spent", which also explains the shut door under H3.
5. **Trigger lamp on the prop:** one amber lamp the same size as the view's diamond (about 1 m), so the kit can carry it and the view's diamond can be dropped once the prop lights itself.
6. **Ground stencil:** a painted hazard hatch on the floor under each rect (ground set g, ASSET-094, as an atlas decal), so the footprint reads in photo mode with the guides hidden.

## Palette rules (art/style/hardlight-ink.md)

State props stay gunmetal, hazard yellow and black, and red lamps. Amber (sodium `#ff9a2e`) is the "shoot me" lamp. Pink and cyan stay Krew-only: the view's "DOOR SEALED" tag is cyan because the Krew sealed it, and "CRUSHED xN" is pink as the pool chip is.
