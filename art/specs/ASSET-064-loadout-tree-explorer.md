---
id: ASSET-064
name: "Loadout tree explorer: frames, four slots, mods and per-frame trees (mockup)"
category: ui
status: spec
owner: art-director
lore_ids: [frame.breaker, frame.longshot, char.spooky-j, place.garage]
target: ui
size: 1600x1340
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, mockup, loadout, garage, frames, tree, mods, world-and-depth]
canon_tags: []
updated: 2026-11-20
---

## Why

kr0, 2026-11-16, Review Desk mark on q-simple-loadout (Change): "Show me a tree I explore with these". The proposal is `design/plans/2026-11-16-world-and-depth.md`, section 7.

## Look

A clickable mockup of Spooky J's bench, in the game's ink comic language (paper panels, thick ink lines, Bangers and Patrick Hand SC, pink and cyan on night indigo). **Explore it live:** https://claude.ai/artifact/BVsWehHaFhTnjQB9xuMuhv (pick frames, slots, parts, mods and tree nodes; slide the uplink nodes to open tiers and frames).

- Four frames on top: Breaker and Runner from the start, Longshot at 2 uplink nodes, Tender at 4 (the live page since the 2026-11-16 crew review; the r1 captures show the first draft's 1 and 2). Each card names its co-op role.
- Five slots (Light arm, Heavy arm, Shoulder, Legs, Core) since r2; each frame adds a trait.
- Each weapon goes Mk I to III (+10% a level) and takes one of two mods on top (r2).
- Parts list for the chosen slot, and two mods per weapon (one fitted at a time) instead of +10% Mk upgrades.
- The frame's tree: its signature move, then three tiers of two nodes; one pick per tier; tiers open at 0, 1 and 3 uplink nodes; free respec.
- A build card that reads the build as one sentence, with three bars (Armour, Speed, Heat).

Captures:

- `a-breaker`: the opening state, Breaker with the pile-bunker's Quake mod and a mortar, two tree picks.
- `b-runner`: Runner with the rail rifle's Chain mod.
- `c-tender-3crowns`: three uplink nodes taken, every frame and tier open, Tender with the Uplink antenna and a full tree.

All names, numbers and node effects are proposed placeholders.

## Prompt

Hand-made HTML and CSS, rendered with headless Chrome. No image model. Source: `research/2026-11-16-loadout-tree/explorer.html` (the same file is the live page).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | live page and 3 captures in `art/drafts/ASSET-064/r1/` |
| r5 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's thread note: the Core slot is back (five slots, Core with two alternatives), each frame's heavy arm plays its own way (Longshot's Scope cannon); 2 captures in `art/drafts/ASSET-064/r5/` |
| r4 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's q-frames note: start with the Breaker, Longshot locked until the first uplink node (frame screen as in Risk of Rain 2), four slots with a starter and one alternative, one track per weapon (Mk II, Mk III with a mod); 2 captures in `art/drafts/ASSET-064/r4/` |
| r3 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's thread notes: Breaker and Longshot only (Runner and Tender shown as Later), each frame its own items (new Marksman carbine for Longshot), tiers at 0, 1, 2 uplink nodes, no boss-specific picks, garage and uplink node names; 2 captures in `art/drafts/ASSET-064/r3/` |
| r2 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's GDD-D126 change: a Legs slot (five slots), frame traits, Mk I to III per weapon with mods on top; 3 captures in `art/drafts/ASSET-064/r2/` (`c-tender-4crowns` replaces r1's 3-uplink node capture) |

## kr0's marks

2026-11-16 (thread): "no i liked the core items slot. i think the different frames should have different heavy arm capabilities specific to their play style. like the longshot should probably get a scope on right click with a fun skill like charging shot to optimal for a perfect combo." Applied in r5.

2026-11-16 (Review Desk, q-frames Yes): "players start with breaker. they can unlock the others. frame selection can happen in garage. like risk of rain 2. simplify the loadouts a lot." Applied in r4.

2026-11-16 (thread): "let's make breaker and longshot the first 2 ... different frames should have different items ... not define things in terms of 'the juggernaut' ... 'garage' everywhere ... Uplink nodes everywhere." Applied in r3.

2026-11-16 (Review Desk, GDD-D126 change): "Keep legs slot. Good simplification with mods. Keep the mk upgrades for parts." Applied in r2.

## Parked (kr0, 2026-11-20)

Review Desk mark **fix**, note: "Let's leave this for later." Parked: off the desk (status back to `spec`), no new art run; the loadout tree screen waits in `design/backlog.md` (Players and interface) until the frames slice (Breaker and Longshot) picks it up.
