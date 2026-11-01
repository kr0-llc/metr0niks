# Concept 4: Netsight (asymmetric)

2026-11-01 · for kr0 · an idea, not a rule. Shared theme and placeholder names are in the [overview](README.md).

![Key art: 04-netsight](../../art/concepts/04-netsight.jpg)

*Key art from Scenario (Gemini 3.1), a mood image only: not a Unity render and not canon.*

## Pitch

One player is the mech. The other is the hacker in the crew's van, seeing the whole district from above as a live holographic map of the city's network. Same city, same match, two completely different games and cameras.

## View and camera

- **Pilot:** third person, a little higher and wider than [Hardlight Raid](01-hardlight-raid.md), tuned for reading the street.
- **Hacker:** a free top-down camera over the district, rendered as a holographic "net view": buildings as glowing wireframes, people and enemies as heat signatures, cameras and turrets as nodes with links between them. The hacker can zoom from the whole district to a single street, and drop into any hacked camera for a first-person peek.
- The two views are the same scene drawn twice with different rendering, so what the hacker sees is always exactly where things are.

## Fantasy

The "guy in the chair" fantasy and the "person in the suit" fantasy in one match, made to depend on each other. The hacker's view also works as a spectator mode.

## Core loop

- **Pilot:** fights in real time as in the GDD: light gun, heavy weapon on the beat, collapses, extraction.
- **Hacker:** spends a limited bandwidth budget on hacks: ping enemies through walls for the pilot, open a route, cut the lights, set a trap, mark a pillar whose collapse would crush a squad, call in a supply drop. Each hack raises the district's alert, which speeds up the government's counter-hackers and reinforcements.
- **Mission (15 to 20 min):** the two cross a district to a target, the hacker finding the way and the pilot clearing it, then extract.
- **Campaign:** a city map; each district taken back changes what the hacker can see and use next time.

## Hacking

The hacker's whole game, played like a small real-time strategy layer: drag a link from a node you own to a node you want, wait while it uploads, defend it from the government's trace. The pilot can help a hack physically by shooting a relay or standing on a junction.

## Co-op

Two players, asymmetric, on two PCs. Four players (one hacker and three pilots) is a stretch goal.

## Mech building

The GDD's six slots for the pilot. The hacker builds a **rig**: programs, bandwidth, and the van's own tools (a drone, a signal booster), with tradeoffs between stealth and power. Both share one scrap wallet, so the crew argues over who gets the upgrade.

## The city

Collapses are planned from above and executed from below: the hacker sees the support structure in the net view (load lines glowing as they strain) and marks the pillar; the pilot breaks it. That makes "the city is a weapon" a team play.

## Enemies

Street enemies for the pilot (drones, walkers, enforcers) and network enemies for the hacker (trace programs, ICE walls, an enemy netrunner who hunts the van). The van parks at a spot the hacker picks at the start of the mission and can move once, slowly, between safe spots. If the trace finds it, security converge on it and the pilot has 30 s to get there; if the van is destroyed, the mission fails. While the pilot defends, the hacker fights the trace on the network.

## Solo story mode

Solo, you are the pilot and the hacker is a story character in your ear, voiced, who opens routes and pings threats on their own and takes a radial of orders. A few story missions flip it: you play the hacker in the van while an AI pilot follows simple orders, which is where the plot about the city's surveillance comes out.

## If hacking is only the look

The van becomes a **spotter**: a drone overhead with a camera, marking targets, calling supply drops and an airstrike, and reading the building's structure by scan. Same asymmetry and the same two cameras, without any network fiction.

## What Unity's renderer is doing

- **Two looks of one scene:** the hacker's camera uses its own renderer from the URP asset's renderer list, with culling masks and Render Objects features, to draw the city as wireframe, scan lines and heat signatures, while the pilot's camera draws the full lit city.
- **Shader Graph** for the hologram look: edge detection, Fresnel glow, scan sweeps that reveal enemies as they pass.
- **Custom Render Graph passes** for an x-ray outline of enemies through walls when the hacker pings them, shown on the pilot's screen too.
- **The pilot's view** uses the full set: Forward+ neon, APV, decals, VFX Graph, bloom.
- **Networked:** two PCs, two cameras with very different costs; the hologram view is cheap and runs on lower hardware such as a laptop.

## Art direction

Two palettes that must feel like one game: the pilot's dirty, wet, warm street and the hacker's clean cyan and pink holograms on black. Each ping and link in the net view appears as a matching flash in the street.

## Story hooks

- **[Story]** The van as the crew's home base and a character; the hacker's voice is the pilot's guide.
- **[Story]** What the network shows that the street doesn't: surveillance on citizens, hidden government sites.
- **[Story]** The enemy netrunner as a recurring rival.

## Keeps and changes from the GDD

kr0: no rule is sacred. This says what each GDD pillar became, so the six can be compared.

| GDD pillar | Here |
| --- | --- |
| Every part is a tradeoff | Kept for the mech, extended to the hacker's rig and the shared wallet |
| The city is a weapon | Kept, and split: the hacker plans, the pilot breaks |
| Hit on the beat (the timing ring) | Kept for the pilot; the hacker plays a different game |
| Scrap only counts if you get out | Kept; the van has to get out too |
| Lose the run, keep the garage | Changed: a failed mission loses the haul; the campaign doesn't reset |

## Risks and limits

- Nearest games: Watch Dogs for hacking a city, Keep Talking and Nobody Explodes for one player guiding another. The difference is that the hacker plans collapses that the pilot carries out.
- Two games to design and balance; the hacker's side must be fun on its own, not a support chore.
- This is [Hardlight Raid](01-hardlight-raid.md) plus an asymmetric role; the pilot fights in the same third-person view.
- Both players need good communication tools (pings, markers, voice).
- Solo play needs at least one AI role, which is significant work.

## First playable slice

One district block, one pilot, one hacker in split screen. Three hacks (ping, open door, mark a pillar), two enemy types, one counter-trace. Proves whether the two views feel like one game.
