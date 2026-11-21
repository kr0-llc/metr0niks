# Garage UI critique, pass 2: whole experience, 2026-11-21

Verdict: a clear step up. The garage now reads as Metr0niks and the three-row cream list is legible. A new player can tell what is buyable. An expert can loadout from the keyboard. What is left is feedback and discoverability: the keys are only shown on PARTS, results still vanish, and two buttons say "FITTED" or "NEED MORE" without saying which action they mean.

## Fixed since round 1
- Three full part rows on cream, no white wash (u01, u03). Names are readable.
- One state per row: FITTED teal, OWNED, price in pink, rarity chip (u04).
- Action button colours: pink only when pressable, teal FITTED, grey NEED 35 MORE (u01, u03).
- Slot tiles name the fitted part (u01 MINIGUN, u04 SHOTGUN), so the loadout is readable at a glance.
- A/D slot, W/S part, Enter fit, with a key line (u01). Expert items 1, 5 and 8 (swap back) are partly met.
- Footer keys are 44 px. Leader lines are gone, so the bezel is cleaner.
- The 16:10, 21:9 and 720p layouts hold, with no clipping of the main controls (u11).

## Remaining fixes, ranked

1. **The result line still collides with the divider** (u04). "BOUGHT · Shotgun" is faint and sits half under the FITTED button, on the divider rule. Move it to the free strip above the DROP IN button, or flash it on the scrap counter ("556 SCRAP  -44"). Teal, 2 s. Spot: `Done()` / `msg` placement, ~line 1275.

2. **The fit shows no stat change** (u03, u04). Picked, the Heat bar gets "+15" (u03). After fitting, the bars go grey and the delta is gone, so the one number a player cares about is shown only before the click. Keep the signed delta (Armour, Speed, Heat, Power, Weight) on the card until another part is picked. Spot: the Refresh() heat chip.

3. **The right-hand second button is ambiguous** (u01, u04). The grey "NEED 35 MORE" beside a FITTED Minigun does not say it is the upgrade. UPGRADE · 61 is a white pill and reads as a text field. Label it "UPGRADE MK II · 35 MORE" or "UPGRADE · 61", make it a pink pill when affordable and grey when not, and put "SPENDS SCRAP" nowhere. Change `UpgradeLabel`/`PlayerWords.NeedMore` (line 995) so NeedMore takes the verb, and restyle `upgrade` (line 506).

4. **Keys are invisible off PARTS and not on the pink focus** (u06, u07). The key line is hidden on POWERS and NEXT MISSION (`ApplyTab` line 714), and Q/E/1-3 for the tabs are never shown. Show one line on all tabs: "Q E TABS · A D SLOT · W S PART · ENTER FIT". On POWERS, add "1 2 SLOT" beside the cards. Spot: `PlayerWords.GarageKeys`, `ApplyTab`. It is also tiny, cyan on a busy bay (u01 bottom left). Put it on the dark plate under NEXT, same type size as NEXT.

5. **Empty slot shows a FITTED button** (u11). An empty SHOULDER shows a teal FITTED on the "EMPTY" card and row. For a new player, FITTED on nothing reads as a bug. Say "BARE" or "NOTHING FITTED" on the row, and hide the action button when the picked row is the already-fitted one. Spot: `Refresh()` label branch, line 861.

6. **First-visit guidance is still one line** (u01). "Nothing to buy yet: drop in, extract, spend the scrap here" is the only hint. It never says the tabs are crew, or what "Opens after First Light" (u03-u07, a box with no cause) means. Replace with a two-step line, "1 DROP IN, EXTRACT SCRAP  2 SPEND IT HERE", and give the grey box a label ("SAFEHOUSE VOWS"?) or hide it until it opens. Spot: the `hint` text, `Note`.

7. **Quick loadouts: still no one-key path across tabs.** NEXT MISSION hides the parts (u07), and the contract strip in the bottom-left is cut to "ALERT 1". Make it "ALERT 1 · FULL COMBO · SCRAP STORM" so an expert fits for the twist without switching tab. Spot: `BuildNote`, the NEXT box. A "last loadout" key (Backspace) is the small step toward saved slots.

8. **The Powers screen needs a visible call to act** (u06). "Click a power to swap it" is in body text, with an UPGRADE pill at the bottom. Add "PICK, THEN CLICK A SLOT" under the title in cyan, and mark the selected card with the pink rim already used on rows.

## Top-5 summary for the caller
See reply.
