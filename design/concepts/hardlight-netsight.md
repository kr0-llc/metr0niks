# Hardlight Raid with Netsight: the chosen direction

2026-11-01 · for kr0 · kr0's pick, still an idea and not a GDD rule. Builds on [Hardlight Raid](01-hardlight-raid.md) and [Netsight](04-netsight.md). Art boards: [art/boards-hardlight/](../../art/boards-hardlight/index.html).

## What kr0 chose

- **Hardlight Raid** is the game: third-person co-op mech raids into government districts that end in demolition.
- **From Netsight:** the holographic view, used as an **overview map where crew powers are played**.
- **In co-op every player gets a mech.** Nobody sits in the van; the hologram map is something every pilot can open.
- Look at **different ways it could look**, including the **ink style** from the old ink prototype (its art is in `art/ink/canon/`, copied from kr0-game-studio).

## The Netsight map

The district as a live hologram: cyan wireframe buildings on black, enemies as orange heat signatures, the crew as pink mech icons, supports drawn with load lines. It is where the crew's powers are played, so the hacker identity shows up as a view and a hand of cards rather than a puzzle.

**Crew powers** (first list, all placeholders):

| Power | On the map | In the street |
| --- | --- | --- |
| Blackout | Draw a circle | Lights and cameras die inside it; enemies lose sight past a few metres |
| Turret hijack | Link a turret node to your icon | The turret fights for the crew for 15 s |
| Structural mark | Tap a pillar; its load lines show what falls | The pillar is weakened and glows; one heavy hit brings it down |
| Supply drop | Place a beacon | A pod lands with armour or ammo, and enemies race for it |
| Ping | Sweep a sector | Enemies there are outlined through walls for every player |
| Decoy | Place a fake crew icon | Security walks toward it |

**Bandwidth** pays for powers. It fills from spiked nodes, Perfect heavy hits and kills, and the crew shares one meter, so co-op players decide together who spends it.

## Three ways the map could work

| Way | How you play a power | Good | Risk |
| --- | --- | --- | --- |
| **A. Tactical overlay** | Hold Tab: the map fills the screen. Solo: time slows to 20%. Co-op: no slowdown, but your mech braces (shield up, can't move) while you're in the map | One clear place for powers; reads well; works solo and co-op | In co-op, a player in the map is a sitting target; the partner has to cover |
| **B. Uplink nodes** | Powers only work at hacked uplink nodes in the street: dock your mech, go into the map, the partner holds the node | Makes the map a place to fight over; ties into the raid's route | Slower; solo needs a deployable turret to cover you |
| **C. Quick-cast minimap** | The map is a corner HUD. Press a power key and the minimap grows; drag to aim and release, all while driving | Fastest; never leaves the action | Small target on screen; hardest to read in a busy fight |

**Claude's suggestion: A, with B as a mission type.** A gives the hologram the screen time kr0 liked in the art; B makes some raids about holding an uplink. C is worth a prototype because it could feel best in fast co-op.

**Solo:** the crew's hacker is a voiced character on the radio. In solo they can play one power on their own each minute, and they comment on the map as you use it. **[Story]**

## Three looks

| Look | What it is | Strengths in the boards | Weak spots in the boards |
| --- | --- | --- | --- |
| **Neon noir** | High-end real-time 3D, wet night, bloom and haze, sodium orange against pink and cyan | The most "Unity URP" showcase; the Netsight board is the strongest of all 18 | Dark scenes; the four player mechs read alike apart from their accent colour |
| **Ink** | The ink prototype's hand-inked lines and flat washes, recoloured for night in indigo and slate with pink and cyan spot colour | Most character; best labelled boards; the enemy and crew boards read clearly; closest to past kr0 work | Needs custom outline and toon shaders in URP; the cyberpunk night recolour drifts from the original cream-paper ink (see `ink-players-b.jpg` for a version closer to the original) |
| **Painterly cel** | Stylised 3D with hand-painted textures, hard cel shadows, rim light, violet and teal dusk | Bold silhouettes; the enemy line-up reads best at a glance | The garage and level are flatter; the busiest look to keep consistent |

All three are reachable in URP 17.6. Neon noir uses the stock lit pipeline. Ink and cel need Shader Graph toon lighting and an outline pass (a full-screen edge pass or inverted-hull outlines). Ink also needs paper texture and watercolour shading.

## What the boards show that the text didn't

- **Names to check:** the boards call the four crew mechs Breaker, Runner, Warden and Longshot. "Warden" is already the GDD's level-5 boss, so the support frame needs another name. All four are placeholders until the story thread names the crew.
- **The image model invents text:** crew names, sign text and a wrong "Metr01niks" spelling appear on some boards. Use them for mood and layout, not for names.
- **Accent colour per player works.** Pink, cyan, lime and amber keep four co-op mechs apart in every look; it's worth keeping.
- **The map is the hero image.** In every look the Netsight board is the one that says "this game is different".

## Next steps

1. kr0 picks a look (or two to compare in motion) and a way for the map to work.
2. Camera and look spike in Unity: one street, one mech, the chosen look's shaders, recorded as video for the phone.
3. Netsight map prototype: the hologram as a second render of the same scene, with two powers (Blackout and Structural mark).
4. Name the crew, the four frames and the powers in the story thread.
