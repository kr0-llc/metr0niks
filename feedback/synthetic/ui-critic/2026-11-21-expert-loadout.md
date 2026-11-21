# UI critic: expert quick-loadout lens (2026-11-21)

## Verdict
Looks right and the model is simple (Buy already fits, no confirm dialogs, saves at once). But it is mouse-only below the tab level. Digits 1-3 and Q/E are the only keys; slots, rows, FIT/BUY and DROP IN need a click. The part list shows about 1.5 cards (t01, t08), so every swap scrolls. Slot tiles show only an icon, so you cannot read your build without clicking each tile. The three stat bars show the picked part's absolute value, not a delta from the fitted part (a "+15" appears only on Heat, t08). Powers need two clicks per swap and no key. No presets. Nothing here needs a rule change.

## Jobs: clicks today vs after fixes
(S = slot click, R = row click, F = FIT/BUY, K = key press)

| Job | Today | After |
| --- | --- | --- |
| Swap a gun (owned) | S, R, F = 3 (+ scroll if not in first 1-2 cards) | 1-2 keys: slot key, then Up/Down + Enter (or R then F) |
| Swap two parts | 6 + scrolls | 2 slot keys + 2 cycles, or 1 preset click |
| Compare before buying | R per candidate; bars are absolute, only Heat shows a delta (t08) | Read deltas on the same panel, 0 extra clicks |
| Buy and fit | S, R, F = 3 (Buy fits, good) | S, R, Enter = 2 |
| Set Netsight powers | tab, power card, slot card = 3 (t13, t14) | 1 key for the tab, then slot key + power key |
| Check next mission | tab click or 3 key; card hides parts (t15) | Strip under the tabs, 0 clicks |
| Drop in | 1 click, no key | 1 key |
| Restore a build | n x 3 | 1 |

## Fixes (UI only)

1. **Keyboard for the Parts tab.** Use A/D (or Left/Right) to step slots and W/S (or Up/Down) to step the list, Enter = Act, Space = DROP IN (guard against typing in seedField). Add to `GarageScreen.Update()` beside `KeyTab` (line 1187); call `PickSlot`, `PickRow`, `Act`, `DropPressed`. Show key caps as small glyphs on the tiles and on the buttons (the Powers cards already have 1/2/R glyphs, t13).
2. **Slot tiles show the part name and a status line.** Under each tile icon (t01: only ICON and "ARM R"), add two small lines: part name, and Mk or a flag (empty, worn, New). In `BuildRail` (line 361) / the tile refresh near line 398. M1 concept has the same slot plate, so this fits the plate.
3. **Delta bars (fitted vs picked).** In the stat panel (t08, right, under the part art) draw the fitted value as a tick mark on each bar and print signed numbers (+12, -3) in cyan/pink beside Armour, Speed, Heat, not just Heat. Hide when picked = fitted. Find the bar refresh in `Refresh()` that sets the "+15" Heat text; extend to all three plus Power and Weight chips.
4. **Taller part list.** The list window shows 1.5 cards (t01, t08, t10) while the stat panel above is mostly empty. Switch cards to a compact row (icon, name, price/state, Mk, stats in one line, about 70 px high) and show 5-6 at once; keep the big card for the picked one only. Change `CardH`/`CardStep`/`ListH` and `BuildCard` (around line 1074). Concept P2 already shows rows that are shorter than today's.
5. **One-key fit from the list.** Double-click (or Enter) on a row = Act on it; with a part already owned, this is 1 click instead of 2. `HlUi.Button` at line 1074: add a double-click handler to call `PickRow(id)` then `Act()`.
6. **Show price state on the row, not only in the main button.** Rows that you cannot afford get "NEED 35" in grey; rows you can get a small affordable dot. Lets you scan without selecting. Row refresh near line 1132. Also show the BUY total change to the scrap counter ("495 > 451") in the button line so the cost lands before the click.
7. **Mission strip always on screen.** The Next Mission tab hides the parts (t15). Put the contract name, sector condition and twist as one chip line in the bottom-left "NEXT: FIRST LIGHT - ALERT 1" box (it already exists, t01) so you fit for it without a tab switch. Keep the tab for the seed field. Edit the note label built in `BuildNote` (line 569).
8. **Saved loadouts (UI over existing fits).** Three quick-slot buttons (L1 L2 L3) beside SAVE CODE (row at y=-503): click saves the current Fitted[] and powers for the player, a second click fits it with the existing `Campaign.Fit` per slot (free if owned; show a refusal for any part not owned). Store the three ids lists in the client preferences, not in the campaign save. Needs one new small view helper; no rule change. If kr0 prefers no new data, at least ship "swap back to last fitted" (key Backspace) using the previous id.
9. **Powers by key and by two clicks.** In t14 you pick a power card, then a slot. Allow pressing 1 or 2 (slot) with a power hovered/selected, or dragging; and show the Mk II delta line ("40 > 34") for every power on its card, not only the selected one (t13 shows it only in the footer). `PickPower` at line 895; cards built at line 538.
10. **Free the button row.** BOUGHT and FITTED lines (t09, t10) sit under the button and, in t11, collide with the first row ("UPGRADED - Mk II" overlaps the list edge). Move the message into the slot tile flash and the scrap counter, leave the button row free; `Done()` at line 1229.

