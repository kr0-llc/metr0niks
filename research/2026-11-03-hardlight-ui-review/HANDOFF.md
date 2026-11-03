# Hardlight UI review: handoff

Moving from the claude.ai project "Metr0niks" to a project in another organization (kr0, 2026-11-03 04:30Z). Start here.

## What was asked (kr0, 2026-11-03)

"review the current hardlight prototype UI on all screens. critique and provide feedback. simplify the UI. create 3 designs for each screen. create UX for the garage, what it looks like to select an item, the human mechanics that live there etc."

Design output only. The Hardlight lead implements; this thread edits no game code.

## Where it stands

- Done: critique, simplification and three mockup options for 10 screens (title, garage, item picking, briefing, HUD, Netsight, extract or Overtime, report, pause and settings, co-op lobby), six UI-wide rules, and the garage cast.
- The review page: `review.html` in this folder, with `img/`. It was published at https://claude.ai/artifact/Mtp1t3PtjXwtA7MKQwGgf7 in the old organization, which the new organization probably cannot open. **Republish `review.html` with its `img/` files as an artifact in the new project**, declaring the `db` capability, so kr0 can mark in the page.
- kr0's marks: none yet (checked 2026-11-03 04:30Z). If kr0 marked on the old page before switching, ask kr0 to re-mark on the new one.
- Marks format (page code): db collection `marks`, doc id = section id (`title`, `garage`, `item`, `briefing`, `hud`, `netsight`, `extract`, `report`, `pause`, `lobby`, rules `p-onestyle` `p-twozones` `p-ondemand` `p-threestats` `p-place` `p-zero`, people `crew-dao` `crew-mech` `crew-hack` `crew-how`), fields `pick` (A/B/C), `mark` (keep/fix/drop), `note`.

## Main findings

- Most screens are forms. Garage right half is a spreadsheet (6 tabs, list, description, 3 buttons, 5 stat bars, derived numbers, seed, DROP IN). HUD stacks four cards over about a quarter of the screen top-left. Pause, settings and Netsight cursor labels are default grey IMGUI.
- Logo 0 reads as an O (METRONIKS): breaks the brand rule.
- Static HUD help line says MINIGUN whatever is fitted and omits Tab, Enter, F. Esc closes Netsight and opens Pause in the same press. Briefing repeats the garage and adds a second confirm; co-op skips it.
- Report: a 7-column wave table is the visual centre; "Affordable now" is cut off by the button.
- Garage: no people. Item art exists (`art/hardlight/items/*-card.jpg`) but the garage shows none.

## Garage UX proposal

- The mech is the menu: click a body part, cards for that slot fan up with art, hover ghosts the part on the mech with +/- chips, one button that names the action (FIT, BUY 79, NEED 30 MORE).
- Three people, one job each (all proposed, not canon): Dao Mandela at the counter (buy, sell, contract; `lore/_proposed/char.dao-mandela.md`), a mechanic at the rack and gantry (fit, repair, upgrade; name open), the crew hacker at the holo-table (Netsight hand; `lore/characters/char.crew-hacker.md`; name open). Ways to show them: comic portraits with barks (cheap), ink figures in the 3D bay, or both.

## Sources used

- Current screens: inventory of `unity/Assets/Hardlight/Runtime/Ui/*`, `HlHud.cs`, `NetsightView.cs`, `Garage/*`, `Feel/HlFeelHud.cs`, `Feel/HlPodHud.cs`, `HlGame.cs`, `Assets/Core/Campaign/Parts.cs` on main at 105b28c; captures in `art/hardlight/` (look6, m3-playtest, netsight2).
- Netsight: the lead's paper-map redesign (phase 2 plan A3, `decisions/2026-11-02-hardlight-phase-2-plan.md`) was not on main yet; option A matches it.
- No captures exist for briefing, extract prompt, pause and lobby; those critiques come from code.

## Next steps

1. Republish the review page in the new project; tell kr0 the link.
2. When kr0 marks, transcribe the marks verbatim to `feedback/human/2026-11-03-hardlight-ui-marks.md`.
3. Hand the picks to the Hardlight lead (architect plans the UI slice; crew route per `.claude/skills/metr0niks-crew/SKILL.md`). Names for the mechanic and hacker are kr0's call (lore).
