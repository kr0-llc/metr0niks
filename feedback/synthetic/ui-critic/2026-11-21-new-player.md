# Garage UI critique: first-time player, 2026-11-21

Verdict: the garage looks like the concept and its three crew tabs are a good idea, but a new player cannot tell what is clickable, what state a part is in, or whether an action worked. DROP IN is clear; everything around it is not.

## Findings, ranked by impact

1. **Every state is the same pink pill** (t02, t08, t10, t03). "NEED 44 MORE" (can't afford), "BUY FROM DAO · 44" (can), "FITTED" (a status, not a button) and DROP IN all use the same hot pink. A new player clicks FITTED and wonders why nothing happens, and reads NEED 44 MORE as an action. Fix: only actionable buttons are solid pink. FITTED becomes a flat teal label with a tick and no button frame. NEED 44 MORE becomes a grey disabled pill, with the missing scrap in red. Keep BUY and FIT pink.

2. **The part list is cropped and washed out** (t01-t03, t20). Only 2 rows and a sliver of a third show, the only scroll hint is a tiny "V", and a white gradient covers the left half of each row so the part names look faded. At 1280x720 it is worse. Fix: shorten the stat card or the rows so 3 full rows show. Add a visible scrollbar and a "3 more" line at the bottom. Drop the white wash and put names on a dark strip.

3. **Row badges don't separate owned, fitted and buyable** (t02, t10, t11). The price (44), FITTED, OWNED and rarity all sit in the same corner in similar type. A bought-but-unfitted part and a fitted one look alike, and unaffordable rows are not dimmed. Fix: one badge per row, in distinct styles. FITTED gets a solid pink tab. OWNED gets a teal tick. A price gets a coin icon. Rows you can't afford drop to 60% opacity with the price in red.

4. **Action feedback is clipped and fades** (t09-t11, t16). "FITTED · Shotgun" and "UPGRADED · Mk II" appear in small teal text half hidden under the button row. The scrap counter changes (600 to 556) with no flash. The stat bars show no change after fitting, because the heat "+15" goes away. Fix: put the result line in a toast under the scrap counter for about 2 s. Flash the scrap number red with a "-44". Keep the stat delta visible on the card until the player picks something else.

5. **No first-visit guide** (t01). The only hint is "Nothing to buy yet: drop in, extract, spend the scrap here." It sits at the top centre, away from the controls, and disappears once there is scrap. It does not say that tabs are the crew, that parts go in slots, or that DROP IN starts the raid. Fix: a three-step strip, "1 Pick a slot · 2 Pick a part · 3 DROP IN", shown until the first drop. Move the 0-scrap hint to sit under the list.

6. **Slot tiles don't say what they hold** (t03-t07). Core and Shoulder show a bare icon with no name or state, so empty and unlocked look the same. Arms show the art but not the part's name. The label "Opens after First Light" floats at bottom left with no subject (the Frame? Collection?). Fix: add a small caption under each tile ("EMPTY" or the part name). Attach "Opens after First Light" to the Longshot tile, where it belongs.

7. **The Powers tab hides what is selected and what costs what** (t13, t14). No slot shows a selection ring. "Mk I · 40" is Bandwidth cost, but the screen never says so. UPGRADE · 35 does not name its target. Supply ("from a salvage crate") and Trace ("always on") look like broken slots. Fix: ring the selected slot and write "UPGRADE BLACKOUT · 35". Label the costs "40 BW". Show locked slots with a padlock and "Locked: salvage crate".

8. **Next Mission is a wall of small text and the seed field is intimidating** (t15). A long seed line, "Blank = random" and a twist sentence sit at the same size as the contract. Nothing says "fit for this". Fix: the contract name and reward go large. Fold the seed field into a closed "Replay a seed" row. Add one line, "Tip: wrecking crews like a shotgun", taken from the contract.

9. **Unlabelled icons and small corner buttons.** The gear next to the scrap count has no label (t01). SAVE CODE, COLLECTION and BACK are small dark pills at the bottom edge (t16). After SAVE CODE the button says "COPIED", but the code string is cut off and sits close to the next button. Fix: a "Settings" tooltip on the gear. Bring BACK up to the size of a real button. Show "Save code copied to clipboard" as a toast.

10. **Frame tile is ambiguous** (t12). BREAKER "your frame" and a greyed LONGSHOT with COMING SOON look clickable, and clicking Longshot gives no response. Fix: the Longshot tile gets a no-hover cursor and a tooltip, "Second frame, not built yet".

11. **Keyboard shortcuts are invisible** (1-3 and Q/E change tabs). Fix: small key caps under each crew tab.

## What already works

- DROP IN is the biggest, clearest button in every screenshot, always in the same place.
- Crew portraits as tabs, with the active tab underlined in pink, are readable and carry the Krew's world.
- The stat card is consistent: art, three bars and a one-line description.
- The mech on the pad changes with the pick (t08 shows the shotgun before you buy), which makes the preview feel real.
- Button words follow the GDD (BUY FROM DAO · 44, NEED 44 MORE), so prices and shortfalls are stated in plain numbers.
