# Metr0niks: six design concepts

2026-11-01 · for kr0 · ideas, not rules. Nothing here changes `design/gdd.md`; a concept kr0 picks becomes proposals first, then decision rows.

**The brief, as kr0 gave it:** "Starting from the GDD, create 6 different designs for the game. Disregard previous prototypes. Explore different approaches and views, 3d, 1p, 2.5d. We want to fully leverage Unity's rendering. I'm a fan of cyberpunk aesthetic; I'm thinking we take an angle of a renegade group of hackers who build mechs to fight the dystopian government." The story comes from kr0 in a separate thread, so each concept marks where it plugs in with **[Story]**.

![Key art for the six concepts](../../art/concepts/contact-sheet.jpg)

*Key art from Scenario (Gemini 3.1), one image per concept: mood only, not Unity renders and not canon. Phone-friendly summary: [preview page](https://claude.ai/artifact/P5C7gFMfyuayeEuSEZe5Xx).*

## kr0's answers (2026-11-01)

1. "Hacker" describes the **aesthetic**. Every concept now shows two alternatives: hacking as a verb, and hacking as the look only (see [Hacking: three ways](#hacking-three-ways)).
2. **Co-op is a must**, and there must be a **single-player mode with more story**. Every concept now has a Solo story mode section.
3. **PC, keyboard and mouse**, for now. Controller mentions are gone.
4. **No rule is sacred**: the goal is the best mech game there is, beautiful and fun in single and multiplayer alike. The pillar tables below are a comparison, not a constraint.
5. Previews must work **on a phone**: images, video and web pages, never "open the scene in Unity".

## What this set assumes

- **Engine:** Unity 6.6 (6000.6.5f1) with URP 17.6, as set up in `unity/`. That reverses TDD-D18 (browser JavaScript ships, Unity later); TDD-D22 to D24 are still Proposed, so picking a concept also means deciding the engine row.
- **Platform:** desktop PC, keyboard and mouse. Not the browser: GPU Resident Drawer, GPU occlusion culling, STP, VFX Graph and APV scenario blending need compute shaders and don't run on WebGL.
- **Packages to add:** VFX Graph and Cinemachine aren't in `unity/Packages/manifest.json` yet.
- **Players:** solo with story, and two-player online co-op. Four players is a stretch goal wherever it appears.
- **Baseline left out on purpose:** none of the six is the GDD's own isometric view. The existing Unity prototype ([findings](../../research/2026-10-31-unity-prototype-findings.md)) is that baseline.

## Shared theme (placeholders until kr0's story lands)

| Thing | Placeholder | Why it's a placeholder |
| --- | --- | --- |
| The crew | "the crew" | kr0 names them in the story thread |
| The government | "the government", its forces "security" | Its name, ideology and face come from the story |
| The city | "the city", in districts | The GDD's Overpass Sector 4 can be one district of it |
| Hacking terms | a spike, a node, ICE (counter-intrusion), a trace | Genre terms, so any story can rename them |

Palette in every concept: the crew in brand pink (`#ff4f9a`) and cyan, the government in clinical white, blue and sodium orange.

"The beat" in every concept means the GDD's timing ring (release the heavy weapon 1.0 s after the press), not music. No concept syncs to music yet; that is an idea for the backlog.

## The six

| # | Concept | Camera in combat | One line | Solo story mode | Mission length |
| --- | --- | --- | --- | --- | --- |
| 1 | [Hardlight Raid](01-hardlight-raid.md) | Third person, over the shoulder | Co-op heist raids into vertical districts that end in demolition | A raid campaign with a voiced crew and set pieces | 15 to 25 min |
| 2 | [Twin Seat](02-twin-seat.md) | First person, in the cockpit | Two players in one mech: a pilot up front, a second seat behind | The back seat is a story character you give orders to | 10 to 20 min |
| 3 | [Skyline Cut](03-skyline-cut.md) | 2.5D side-on | Climb and break cross-sections of megastructures | Chapters, one tower each, with side-view cutscenes | 20 to 30 min |
| 4 | [Netsight](04-netsight.md) | Third person, plus an overhead net view for player 2 | One player in the mech, one in the van seeing the network | The hacker is a voice in your ear; a few missions flip roles | 15 to 20 min |
| 5 | [Redline Transit](05-redline-transit.md) | Chase camera, third person on foot | Transforming mechs; rig the route, strike, race out | A heist campaign planned in the hideout | 8 to 15 min |
| 6 | [Cold Boot](06-cold-boot.md) | Tactical orbit, cinematic cuts | A crew's squad of mechs, real time with pause | The main mode: named pilots and a strategic map | 15 to 30 min |

The GDD's match is five waves, about 10 to 15 minutes.

**Overlaps, said plainly.** 1, 4 and 5 fight in the same over-the-shoulder view: 4 is 1 plus an asymmetric second player, and 5 is 1 plus vehicles. 2 and 4 are one product bet (two people, two different jobs) with two camera answers. That leaves four truly different cameras: third person, first person, side-on and tactical.

## Hacking: three ways

kr0 meant "hacker" as the crew's look. These are the three positions each concept can take; each concept file has a "hacking as a verb" section and an "If hacking is only the look" section.

| Way | What it means | Example |
| --- | --- | --- |
| A. Look only | The crew dresses, paints, talks and glitches like hackers; nothing in play is called a hack | Hardlight Raid's spike becomes a harpoon that pulls turrets off their mounts |
| B. A light verb | One button or tool that takes over a thing for a few seconds; the look carries the rest | Hardlight Raid's spike gun, as written |
| C. A role | A player (or a story character) whose whole game is the network | Twin Seat's back seat, Netsight's van |

Claude suggests **B for the main game and C as the story character** in solo: a voiced hacker in your ear or behind your seat gives the crew a face without making anyone play a puzzle game.

## How they compare

| | 1 Hardlight | 2 Twin Seat | 3 Skyline | 4 Netsight | 5 Redline | 6 Cold Boot |
| --- | --- | --- | --- | --- | --- | --- |
| Co-op | Drop-in, same roles | Two seats, two PCs | Drop-in, shared camera | Asymmetric, two PCs | Two-car crew | Split squad |
| Solo needs an AI partner | No (a deployable turret) | Yes, a story character | No | Yes, a story character | No | No |
| Biggest rendering showcase | Dense neon city | Cockpit glass and screens | Real 3D skyline behind a cutaway | One scene, two looks | Speed and streaming | Diorama and film cuts |
| What carries over from the GDD and the Unity prototype | Most: combat, heat, parts, timing ring, supports (redone as fractured pieces) | Combat and parts; camera, HUD and co-op are new | Combat and parts; the level is new | Pilot as 1; the hacker game is new | Walk combat; driving and streaming are new | Parts, ATB and the ring; the rest is new |
| Art cost (1 low, 5 high) | 4 | 3 | 3 | 3 | 5 | 3 |
| Code risk (1 low, 5 high) | 3 | 4 | 2 | 4 | 5 | 4 |
| Smallest slice to prove the fun | 2 weeks | 3 weeks | 2 weeks | 4 weeks | 4 to 5 weeks | 3 weeks |

Costs and slice lengths are Claude's estimates, not measured. Every slice leaves out online netcode, the solo AI partner, and final art; 5 also leaves out city streaming.

## Suggested way to choose

1. **Pick the camera first.** It decides more of the game than any rule. Look at the key art and pick the two slices you most want to play.
2. **Concepts can merge.** Natural pairs: Netsight's hacker as Hardlight Raid's story character; Twin Seat's cockpit as an optional view inside Hardlight Raid; Skyline Cut's cutaway for Hardlight Raid's tower interiors.
3. **Prototype two, not one.** Build the slices of the two favourites side by side for a week or two each, share them as video, then decide.

## Claude's pick

**Hardlight Raid, with Netsight's hacker as the voiced story character in solo.** It is closest to the GDD so most rules carry over, it shows off URP the most, it has the easiest solo story mode (no AI partner needed for play), and co-op is drop-in. **Skyline Cut** is the best second prototype: the cheapest to prove, the most different-feeling, and solo chapters suit a story-heavy single-player mode.

## Questions for kr0

1. Which two cameras do you want to play first?
2. Which hacking way (A, B or C) do you like, now that each concept shows them?
3. Should the solo story mode and co-op share one campaign, or is co-op its own mode of replayable missions?

## Backlog

Follow-up work, roughly in order. Each line is one thread-sized task.

| # | Work | Agent | Needs |
| --- | --- | --- | --- |
| 1 | kr0 picks two concepts (or a merge) and a hacking way | kr0 | This doc |
| 2 | Phone preview pipeline: record Unity play as video (Unity Recorder) and publish captures and clips to a page kr0 can open on a phone | implementer, verifier | The Unity project |
| 3 | Engine decision: settle TDD-D22 to D24 against the pick (Unity, desktop, not browser) | architect, with kr0 | Item 1 |
| 4 | URP spike on Unity 6.6: confirm and cost Forward+ light caps, GPU Resident Drawer, APV scenarios with destructible pieces, STP, decals, VFX Graph, a custom volumetric pass, object motion blur, and the cockpit refraction pass | implementer, verifier | Item 3 |
| 5 | Camera spike: one test scene per picked camera with a placeholder mech, captured as video | implementer | Items 2, 4 |
| 6 | First playable slice of pick A | architect, implementer, reviewer, verifier | Items 1, 5 |
| 7 | First playable slice of pick B | same | Items 1, 5 |
| 8 | Fold the story in: map every [Story] hook to kr0's story beats, and design the solo story mode's structure | architect, with kr0 | kr0's story thread |
| 9 | Name the crew, the government, the city and the hacking terms | kr0 | Item 8 |
| 10 | Destruction for the chosen camera: voxels, pre-fractured pieces or both, with the sim owning collapse outcomes, as a TDD option paper | architect | Items 1, 4 |
| 11 | Hacking design paper for the chosen way (A, B or C) | architect | Item 1 |
| 12 | Solo AI partner design (only if 2 or 4 is picked): the story character's orders, behaviour and dialogue | architect | Item 1 |
| 13 | Co-op netcode fit for the pick (the Relay plan in TDD-D22 to D24 assumes the old game) | architect | Items 1, 3 |
| 14 | Rewrite the GDD's Overview, Controls and camera, and Non-goals (story, view, browser) for the pick, as Proposed rows | architect, with kr0 | Items 1, 8 |
| 15 | Mech art bible for the chosen camera distance (third person and first person need far more detail than isometric) | anyone making art | Item 1 |
| 16 | More key art for the two picks: a second angle, a combat moment, the HUD | anyone making art | Item 1 |
| 17 | Audio direction: the cockpit, the city, the crew's radio, and whether the timing ring syncs to music | anyone | Item 1 |
| 18 | Reference play list for each picked camera, with what to take from each game | anyone | Item 1 |
| 19 | A concept template in `design/` so future concept rounds share one shape | architect | None |

## Related

- [Review of these concepts](../../feedback/synthetic/2026-11-01-six-concepts-review.md)
- [Design workflow notes](../../research/2026-11-01-design-workflow-notes.md)
- [GDD](../gdd.md), [proposals](../proposals.md)
