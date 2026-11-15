# Hardlight UI review, round 2 (2026-11-13)

kr0 (2026-11-13): "before build kick off the thread that was working on redoing the UI. have it redo its entire process again. it is free to use scenario or any other model. i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had."

Built on main at 695a1f1e. Sources: a code inventory of `unity/Assets/Hardlight/Runtime/{Ui,HlHud.cs,NetsightView.cs,Garage,Feel}` and `HlGame*.cs`; the fresh capture walk in `art/hardlight/playtest/2026-11-13-ui/` (see its README); round 1 and kr0's marks of 2026-11-03 ([marks](../../feedback/human/2026-11-03-hardlight-ui-marks.md), [round 1](../2026-11-03-hardlight-ui-review/HANDOFF.md)). Mockups are art specs ASSET-054 to ASSET-061 on the Review Desk; splash art is ASSET-052 (title diorama) and ASSET-053 (district drop panels).

What round 1 asked for and what shipped: the garage moved to one panel, three bars and a single action button (ASSET-044), the contract left the HUD ([GDD-D86](../../decisions/gdd-decisions.md)), the Netsight map became a paper frame, Tab toggles it ([GDD-D72](../../decisions/gdd-decisions.md)). Not done: title A (still a centred card), briefing A (still a full screen, plus a second confirm), extract A, report A (still a wave table), pause A + settings B (settings still default-grey IMGUI), the logo zero.

## Across every screen

1. **Grey IMGUI is still in the player's path.** Title "RESUME FROM CODE" box, both Settings drawers (title and pause), and the dev console (in every build) are default Unity grey. Settings has no Esc handling (only Done). Rule kept by kr0 2026-11-03: one look everywhere.
2. **Key collisions.** Esc in the Netsight map closes the map and pauses in the same press (`HlInput.cs:79`, `HlGame.Update`); kr0 asked 2026-11-03 for Tab-only close and Esc = pause. Tab is focus-step in menus and the map in the raid. Enter is Extract in the raid and "press" in menus. R is Trace in the HUD and Restart in the standalone runner.
3. **One thing, many names.** Uplink / Upl1nk / UPLINK NODE / EXTRACTION / ZONE CHARGED for the same objective. Trace / "reveal and mark all" / TRACED. "Replay code" and "Resume code" are two codes with near-identical labels, both on the report.
4. **Numbers disagree.** Briefing says "Clear four waves"; the HUD says "WAVE n/5", "Final wave", "Wave 5 cleared". Hand hints say "1 and 2 cast", "1 2 3 cast" and "1 to 3 cast" (slot 3 starts locked). The report keeps an "OT" row from the removed Overtime ([GDD-D102](../../decisions/gdd-decisions.md)).
5. **The same fact in four places.** Contract: HUD strip, pause card, garage sticky note, report. Level/seed/condition: chip, pause, briefing, report. Pods: LoopHud rings and HlPodHud edge arrows.
6. **Text too small for 1080p.** Garage tabs 15 pt, fold texts 15 to 20 pt, effects line 17 pt, resume code 16 to 20 pt.
7. **Resume code is the only save, and it is hidden.** Campaigns are not saved (`PersistCampaign=false`). The code to copy is in the garage's "Replay a seed" fold and on the report; loading it is a grey box on the title. Quit and NEW CAMPAIGN discard the campaign with no warning.
8. **No moment between garage and raid.** DropIn cuts straight to the raid (no loading art); the briefing before it is a text wall plus a second confirm (DROP IN, then DEPLOY). kr0 liked the drop-splash idea (round 1, briefing A).

## Screen by screen

### Title
- Centred paper card over the city hides the art; five buttons of equal weight. kr0 picked A (logo bottom-left over the art, one CONTINUE) and asked for the art to be "animated like a diorama we watch people move around the scene working".
- "Banked scrap" before a campaign exists means nothing; "No campaign yet" is fine.
- Resume box is grey IMGUI bottom-right, disconnected from CONTINUE.
- The controls footer on the title is noise before play.
- Logo: the 0 must read as a zero (kept by kr0 2026-11-03).

### Co-op lobby (lower priority: single player first)
- Entry face shows host, join and LAN fields at once. Two codes again (room code vs invite).
- Works; restyle only after solo.

### Garage
- Much better than round 1. Left: mech on a turntable wearing the previewed part; crew NPCs animate behind it.
- Scrap chip has no label; the two tiny links ("Netsight hand", "Replay a seed") hide two of the most important things (your abilities, your save code).
- Part list shows only three rows; tabs are 15 pt words.
- The Netsight hand fold is a 720x290 text panel with a long hint; it is a second loadout that deserves a place (kr0 2026-11-03: the hacker at the holo-table).
- The crew are scenery: Dao, Spooky J and Dz33 are canon sheets (ASSET-036 to 038) but never speak or own a job (kr0 picked C: portraits for talk plus figures in the bay).
- No Esc/Back button; Esc goes to the title and silently ends the campaign context.

### Briefing
- A full screen of text plus DEPLOY in a different red than every other confirm. Repeats the garage (contract) and the frame list.
- "Clear four waves" contradicts the HUD.
- kr0 picked A in round 1: no screen, a drop splash.

### In-raid HUD
- Top-left column stacks pilot panel, effects row, comms card, condition chip and (co-op) partner card from y 40 to y 610: about a third of the screen height on the left edge.
- "P1" on every bar in solo; armour and heat are both pink.
- Bandwidth number and hand cards are built but hidden on the street; only a pip says a power is affordable. The player can't plan a cast without opening the map.
- Comms (always on) and tips (toggle) are two typed-text systems with similar looks in different places.
- Top centre carries wave line, contract strip, toast, boss bar or extraction strip, breather strip: five things in one column.
- Footer controls line duplicates the training nudges.
- Good: crosshair-anchored heavy ring and grade stamp, the HOLD E ring, tip cards avoiding enemies.

### Uplink and extract
- The flow (get to the uplink, hold E, hold the zone, extract) is clear in comms but labelled four ways on screen.
- The 6 s "ZONE CHARGED · ENTER: EXTRACT" card returns the wall-of-numbers problem; with Overtime gone it is a confirm with one choice, so it can be a stamp or automatic.

### Netsight
- Paper frame, legend, compass, dock at the cursor: a big step up. Still: legend lists 8 entries permanently; title tab repeats the HUD wave line; hint strip is a sentence.
- kr0 2026-11-03: likes the cyan cyberpunk hologram, wants it in ink. ASSET-039 was retired; open.

### Pause and settings
- Pause is now ink and holds the contract, run info and controls (good, as asked). FAILED status unreachable (hard-coded false).
- Settings is grey IMGUI with raw decimals ("0.110"), no Esc, no effects volume, no reduced-effects toggle (F8 only), no key list.

### Report
- 96 pt title and BANK count-up are good; the 7-column wave table still dominates; "Affordable now" is a run-on line; two codes; the "OT" row.
- kr0 picked A in round 1: comic page (bank, best moment, contract stamp; details folded).

## Mockups on the Review Desk

| Asset | Screen | Options |
| --- | --- | --- |
| ASSET-052 | Title diorama art (art-director) | see spec |
| ASSET-053 | District drop splash art (art-director) | see spec |
| ASSET-054 | Title and resume | see spec |
| ASSET-055 | Drop splash and loading (replaces the briefing) | see spec |
| ASSET-056 | Garage, crew and Netsight hand | see spec |
| ASSET-057 | In-raid HUD | see spec |
| ASSET-058 | Uplink, extract and boss | see spec |
| ASSET-059 | Netsight in ink | see spec |
| ASSET-060 | Pause and settings | see spec |
| ASSET-061 | Report | see spec |

## Confirmed on the fresh captures (2026-11-13)

The capture set [art/hardlight/playtest/2026-11-13-ui/](../../art/hardlight/playtest/2026-11-13-ui/README.md) (31 screens, Linux dev build of 695a1f1e, music off) backs the critique above and adds these:

- **Settings in a raid draws over the vitals** (`23-pause-settings.jpg`): the grey IMGUI panel sits on top of the armour, heat and heavy bars, with the text unreadable on both. Strongest case for ASSET-060 a/b.
- **Report table puts everything in wave 5** (`18-report-extracted.jpg`): waves 1 to 4 show 0 kills, 0 dealt and 0 s, wave 5 has all 24 kills and 205 s. Either per-wave stats are lost or the table is wrong; a bug for the build thread, and a reason to drop the wave table (ASSET-061 a).
- **Report highlights run over the table headers** (same shot): "Salvage crate left behind" and "Left on the floor" overlap TAKEN and PERFECT.
- **The lobby prints every local IP address on one line** (`27-coop-lobby-lan.jpg`, blurred in the capture): show one address with a copy button.
- **Footer hint line is 8 to 10 items long** (`08-raid-combat-hud.jpg`): the strongest case for ASSET-057 a (two zones) or c (gutter).
- **Dev build:** typing in the IMGUI text fields (resume code, seed) threw ArgumentOutOfRangeException in TextEditor.DeleteSelection.
- Not reached: online co-op, the in-raid death moment (the report replaces it within 2 s, which is itself the "no death moment" issue), F8 reduced effects.

## Carried over from "Rework Hardlight garage and contracts" (2026-11-07 to 08, merged 2026-11-15)

kr0 asked to fold that older UI thread into this one. Its work is all on main (garage rework from concept ASSET-044 #1, contract off the HUD, plain contract words, GDD pay, minigun barrels hidden when another arm weapon is fitted); [GDD-D86](../../decisions/gdd-decisions.md) and [GDD-D87](../../decisions/gdd-decisions.md) are in the decision log. What carries forward:

- **kr0's garage rules (2026-11-08):** "keep this simple", "don't have multiple workbenches in garage", three stats not five, one bay, the cream paper panel (ASSET-044 concept #1), crew NPCs in the background who sometimes walk around or work. Read the ASSET-056 options against these: **b-stations (three crew stations as tabs) risks the "multiple workbenches" no**; build it, if at all, as tabs on the one panel with the crew as portraits, never as separate places. a-refined is the safest fit.
- **Contracts are shared by the lobby and progress counts both players' work** (kr0, 2026-11-08); the new GDD says the same. Every mockup shows one shared contract.
- **Shown on the mech, before you buy:** a fitted or selected part shows on the garage mech at once; any garage redesign keeps the large mech with the part on it.
- **Unbuilt leftovers:** the GDD's other seven contracts were parked on `backup/windows-2026-11-10/hold/contracts-3b` (WIP). The 2026-11-15 GDD keeps three contracts (Bring it down, Full combo, Wrecking crew) and moves the rest to `design/backlog.md`, so that branch stays parked.

## Consistency with the 2026-11-15 GDD rewrite

The GDD on main now describes the game as built: the raid boss is the **Juggernaut** (the Warden is in the backlog), three sector conditions (Reinforced, Heat wave, Scrap storm), three contracts. Fixed in the drafts: ASSET-055 c and d (Reinforced's new effect, Scrap storm instead of Night) and ASSET-057 d (boss bar says Juggernaut). **Canon ASSET-058 boss banner (`art/ui/canon/uplink-boss-banner-v1.jpg`) still says WARDEN** over a Warden-style picture; canon art is not changed without kr0, so the build should letter it JUGGERNAUT, or kr0 marks a relabelled copy.
