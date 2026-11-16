---
id: ASSET-057
name: "Hardlight in-raid HUD: mockups"
category: ui
status: canon
owner: art-director
lore_ids: [faction.crew]
target: ui
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: [art/ui/canon/hud-v1.jpg]
tags: [hardlight, ui, mockup, hud, redesign-r2]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Round 4 (r3), for kr0's note: info on the reticle (heat, weapon-specific indicators), built from the layout kr0 starred (r2 c-boss), alternatives and polish.

- `a-reticle-arcs`: kr0's layout; heat on the reticle's left arc, heavy charge on the right
- `b-perfect-window`: the Perfect window as a white band on the heavy arc
- `c-shotgun`: the shotgun's 30 m reach and spread; past it the reticle says too far
- `d-rail`: the rail rifle's pierce line and how many it will hit
- `e-overheat`: the heat arc turns red; one warning under the reticle
- `f-minimal`: only armour and Bandwidth as bars; heat and heavy on the reticle alone

Round 3 (r2), for kr0's note: keep armour and heat as bars, keep the boss bar, Bandwidth goes with them with its ticks, no flat card at the bottom, more variation, real in-game frames as backgrounds (2026-11-13/14 captures).

- `a-stack-left`: armour, heat, Bandwidth stacked top-left; ticks every 10 and ▼ markers at power costs; powers listed under
- `b-bottom-left`: the three bars bottom-left by the mech; powers as one key row
- `c-boss`: the Juggernaut bar top-centre with the uplink line under it
- `d-reticle`: heat and heavy charge on the reticle, armour and Bandwidth short bars under it
- `e-combat`: option A in a busy wave
- `f-coop`: the partner's armour as one slim row under yours

Round 1 (r1): Today: the top-left column stacks pilot panel, effects, comms, condition and partner card down to a third of the screen; armour and heat are both pink; the Bandwidth number and hand cards are built but hidden, so a cast can't be planned without the map; five things share the top centre. Star the options to build; Fix with a note to mix them. kr0 2026-11-03 kept the rules 'show it when it changes' and 'one look everywhere'; the HUD layout was not picked yet.

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-two-zones`: HUD A: two zones: objective top-centre, everything about your mech at the bottom; comms bottom-left above the vitals
- `b-reticle`: HUD B: armour and heat as arcs around the crosshair; edges almost clean
- `c-gutter`: HUD C: comic gutter: the whole HUD in a cream panel border at the bottom
- `d-busy`: HUD A under load: boss, uplink, Overclock, combo, a tip and comms at once, with a fixed priority
- `e-callouts`: HUD redlines: what moves where, from today's HUD


## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 5 mockups in `art/drafts/ASSET-057/r1/` |
| r2 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 6 mockups in `art/drafts/ASSET-057/r2/`, source `research/2026-11-13-hardlight-ui-review/mockups-r2.html` |
| r3 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 6 mockups in `art/drafts/ASSET-057/r3/`, source `research/2026-11-13-hardlight-ui-review/mockups-r3.html` |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): a to c said WAVE 2/4 (fixed to 2/5); d showed uplink charge while the boss lives, an 8 s Overclock and a mislabelled boss (fixed: charge waits for the boss, 15 s x1.5, Warden). Still open: e moves the sector condition off the HUD, which [GDD-D86](../../decisions/gdd-decisions.md) keeps. Pick: a or b.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): ▼ cost marks now show, b lost its card, c says the uplink charges during the fight, d shows wave 5, e heat matches, co-op says P2. Pick: a, with c for the boss.

## Critic (2026-11-16, r3)

r3 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r4.md): d now says the rail goes through every enemy in line out to 126 m; e shows heat locked at 100 with seconds (not a warning at 92); heat warnings use orange, not State red. Pick: b (Perfect window), f as the minimal alternative.

## kr0's marks

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "i like being able to see the armor and heat as bars. i like the boss health. i think the bandwidth meter can be with health and armor. i like the ticks for it. i don't like the flat card in the bottom. give more variation. use the real in game view not concept art as a backgroun.". Answered by run r2.

2026-11-16 (Review Desk, sub-20261116014841-427): **fix**, note: "We do want info on the reticle display like heat or weapon specific indicators. marked the layout I like the most.give alternatives. And polish.". Starred: ASSET-057-r2-c-boss.jpg. Answered by run r3.

2026-11-16 (Review Desk, sub-20261116031348-610): **keep**, note: "Let's keep this one but keep the reticle simple for now. I like the way it works in headlight currently." Starred r3 a-reticle-arcs, moved to `art/ui/canon/hud-v1.jpg`: build the layout (bars top-left with Bandwidth and ticks, boss bar top-centre, powers listed) and keep today's Hardlight reticle; the reticle arcs are not for now.
