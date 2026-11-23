---
id: ASSET-064
name: "Loadout tree explorer: frames, four slots, mods and per-frame trees (mockup)"
category: ui
status: retired
owner: art-director
lore_ids: [frame.breaker, frame.longshot, char.spooky-j, place.garage]
target: ui
size: 3840x2780
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, mockup, loadout, garage, frames, tree, mods, world-and-depth, garage-rework, compare]
canon_tags: []
updated: 2026-11-23
---

**Retired 2026-11-23** (Review Desk, kr0): "lets drop this for now". Drafts moved to `art/drafts/ASSET-064/_retired/`.

## Why

kr0, 2026-11-16, Review Desk mark on q-simple-loadout (Change): "Show me a tree I explore with these". The proposal is `design/plans/2026-11-16-world-and-depth.md`, section 7.

## Look

**r6 (2026-11-23): three other loadout views**, for kr0's fix mark of 2026-11-20 (below) and the same day's note on the garage ("I can't see the comparison the picture is black. This ui needs major rework"). Each is a full 1920 x 1080 garage Parts screen (text 22 px or more), not a tree: the frames and trees stay parked in the backlog. Real data from `design/gdd.md` on main (Parts, Weapon upgrades, Wear and repair, Garage): the six slots, the 21 parts in the table (the Salvage magnet has left it), real prices, rarities and stat changes, Mk I to III with the real upgrade prices, wear that cuts the helpful stat changes, the one Repair button priced by rarity, and the one action button in the GDD's words (FIT, BUY FROM DAO · 79, NEED n MORE, FITTED). Synergy lanes per part come from the code's part table. One example save: 112 scrap banked; Minigun Mk II, Pile-bunker Mk I, Cryo-vent heatsink worn 20%, Strider servo-legs worn 35%, Core empty, Reactor Mk1; the Shotgun owned. Words follow GDD-D151 (mission, NEXT MISSION · DAO, DROP IN, Krew). Part art is the item cards (ASSET-043, `unity/Assets/Hardlight/Resources/HlItemCards/`) and the Breaker is its canon turnaround (ASSET-013); both are read by relative path, nothing copied. Stat changes use the game's own colours: cyan better, pink worse (State red stays off crew UI). Each capture has a caption band: what the view is, good at, bad at, and how a pad drives it.

- `a-exploded` (**Exploded mech**): the Breaker stands large in a paper bay; six callouts on its body (Shoulder, Arm-R, Legs on the left; Reactor, Core, Arm-L on the right) with leader lines, each showing the fitted part, rarity, Mk pips and wear. The picked slot's callout turns pink and its parts fan out as cards on the right; the card you point at lands on the mech in an ON THE MECH bubble; under the fan: the three bars, the Power and Weight chips, "Fitted now", the one button, then Upgrade and Repair. Shown: Arm-L, pointing at the Plasma cutter, BUY FROM DAO · 79.
- `b-rack` (**Dao's rack**): every part as a card on a pegboard, one column per slot; rarity is the card's edge colour (grey, blue, purple as in the game); owned cards say OWNED with Mk pips and wear and a FITTED ribbon; the rest carry Dao's price tag, greyed with "158 · NEED 46" when the bank can't cover it; Shoulder and Core have "leave empty". A build strip along the bottom holds the six slots: the picked card shows as a dashed "TRY" socket, with the bars, chips and the one button beside it. Cards drag onto their socket. Shown: Siege treads picked, NEED 10 MORE.
- `c-blueprint` (**Spooky J's blueprint**): a drafting sheet. Slot tabs and the slot's part list on the left (with a small Breaker); FITTED and CANDIDATE side by side as big cards; under them a compare table, two bars per stat with both numbers and an arrow for the change (Armour, Speed, Heat, Power, Weight and top speed in m/s after weight); on the right the build's five synergy lanes (Heat, Timing, City, Swarm, Netsight) with what the swap adds or drops, and the one button with Upgrade and Repair. Shown: Arm-R, Minigun Mk II vs Shotgun Mk I, FIT, heat +15, power +10, top speed 8.7 to 8.5 m/s, Swarm +1.

Earlier runs (r1 to r5), the tree explorer:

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

Hand-made HTML and CSS, rendered with headless Chrome. No image model. r6 source: `art/drafts/ASSET-064/_retired/r6/views.html` (one page, three tabs; open it from the repo so the card and Breaker images resolve; keys stand in for a pad). It lives in the run folder rather than `research/` because the art director writes only in `art/`. r1 to r5 source: `research/2026-11-16-loadout-tree/explorer.html` (the same file is the live page).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r6 | 2026-11-23 | hand (HTML, headless Chrome at 2x) | none | 0 | kr0's desk fix "Give another 3 types of load out ui views": three garage Parts views (exploded mech, Dao's rack, Spooky J's blueprint) on real GDD parts, as inputs to the garage rework; page `art/drafts/ASSET-064/_retired/r6/views.html`, 3 captures in `art/drafts/ASSET-064/_retired/r6/` |
| r1 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | live page and 3 captures in `art/drafts/ASSET-064/_retired/r1/` |
| r5 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's thread note: the Core slot is back (five slots, Core with two alternatives), each frame's heavy arm plays its own way (Longshot's Scope cannon); 2 captures in `art/drafts/ASSET-064/_retired/r5/` |
| r4 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's q-frames note: start with the Breaker, Longshot locked until the first uplink node (frame screen as in Risk of Rain 2), four slots with a starter and one alternative, one track per weapon (Mk II, Mk III with a mod); 2 captures in `art/drafts/ASSET-064/_retired/r4/` |
| r3 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's thread notes: Breaker and Longshot only (Runner and Tender shown as Later), each frame its own items (new Marksman carbine for Longshot), tiers at 0, 1, 2 uplink nodes, no boss-specific picks, garage and uplink node names; 2 captures in `art/drafts/ASSET-064/_retired/r3/` |
| r2 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | kr0's GDD-D126 change: a Legs slot (five slots), frame traits, Mk I to III per weapon with mods on top; 3 captures in `art/drafts/ASSET-064/_retired/r2/` (`c-tender-4crowns` replaces r1's 3-uplink node capture) |

## kr0's marks

2026-11-20 (Review Desk, art-asset-064): **fix**, note: "Give another 3 types of load out ui views." Same day, on q-garage-finish (Another pass): "I only see the new item pictures. I think garage looks bad. I can't see the comparison the picture is black. This ui needs major rework." Answered by r6.

2026-11-16 (thread): "no i liked the core items slot. i think the different frames should have different heavy arm capabilities specific to their play style. like the longshot should probably get a scope on right click with a fun skill like charging shot to optimal for a perfect combo." Applied in r5.

2026-11-16 (Review Desk, q-frames Yes): "players start with breaker. they can unlock the others. frame selection can happen in garage. like risk of rain 2. simplify the loadouts a lot." Applied in r4.

2026-11-16 (thread): "let's make breaker and longshot the first 2 ... different frames should have different items ... not define things in terms of 'the juggernaut' ... 'garage' everywhere ... Uplink nodes everywhere." Applied in r3.

2026-11-16 (Review Desk, GDD-D126 change): "Keep legs slot. Good simplification with mods. Keep the mk upgrades for parts." Applied in r2.

## Parked (kr0, 2026-11-20)

The tree explorer (r1 to r5) stays parked; r6 brings the item back to `review` for the three loadout views only.

Review Desk mark **fix**, note: "Let's leave this for later." Parked: off the desk (status back to `spec`), no new art run; the loadout tree screen waits in `design/backlog.md` (Players and interface) until the frames slice (Breaker and Longshot) picks it up.
