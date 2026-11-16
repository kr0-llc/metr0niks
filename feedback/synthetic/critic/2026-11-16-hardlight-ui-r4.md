# Critic: Hardlight UI r4 (ASSET-057 r3 HUD, ASSET-061 r3 report), 2026-11-16

Docs: design/gdd.md (lines cited), kr0 notes from the brief. Drafts are not canon. Every image was opened.

## ASSET-057 r3 (HUD)

kr0 note met overall: heat and heavy charge sit on the reticle (a, b, e, f), armour/heat/Bandwidth bars stay top-left with the Bandwidth ticks, boss bar kept, no bottom card. Weakness: a/b/f are the same frame, c/d/e are the same frame, so "alternatives" are thin. Alternatives all keep the left/right arc split, only the readout text changes.

| File | Verdict | Notes |
| --- | --- | --- |
| a-reticle-arcs | PASS 0.80 | Matches kr0's layout. Defect: bottom-right waypoint markers read "40 M" and a clipped "?0 M" (two overlapping triangles, text collides). Unreadable. |
| b-perfect-window | PASS 0.82 | Perfect window is a white band at the end of the heavy arc, label PERFECT WINDOW, "release in the white". Fits gdd.md:169-170 (Perfect 1.0 s +/- 0.086 s). Same overlapping "40 M / ?0 M" defect as a. Best of the boss-frame set for the timing ring. |
| c-shotgun | PASS 0.68 | "SHOTGUN . TOO FAR: 42 M" is consistent with the ~30 m shotgun reach (gdd.md Arm-R table). Dashed spread circle is faint. Label text sits on a dark building and the red fence line, mild legibility problem. No target is marked at 42 m, so "too far" refers to nothing visible. |
| d-rail | FAIL | Label "RAIL RIFLE . PIERCES 3" contradicts gdd.md:272 "through every enemy in line" (no cap; also gdd.md:161 pierce). The dashed line shows no 126 m reach and does not run through any enemy. "HEAVY READY" is drawn over a neon sign and is hard to read. |
| e-overheat | FAIL | "OVERHEAT . EASE OFF" shows at heat 92, but overheat is at 100 and then a 3 s lock (gdd.md:209); the Interface line wants "locked" with seconds (gdd.md:438). Mislabel, no lock countdown. The label sits on a red enemy, low contrast. Government red is used for the player's heat bar, arc and floor glow (art/style/hardlight-ink.md: red belongs to the government), low-severity palette note. |
| f-minimal | PASS 0.70 | Armour + Bandwidth bars only, heat and heavy on the reticle. Heat is not a bar, which kr0 liked earlier, so it is an alternative, not the base. Same "40 M / ?0 M" collision. The "44/60 deg" style heat readout beside the reticle is unlabelled. |

Checked and fine in all: Blackout 40, Decoy 25, Trace 20 on R (gdd.md:234-243); Bandwidth 0-100 with markers at 25 and 40 matching Decoy and Blackout; "UPLINK CHARGING 40%" under the Juggernaut bar (the charge runs during the fight). Supply 50 is not shown, correct, it is an unlock not in the starting hand. Trace has no tick marker (minor).
Missing vs gdd.md:438 (not kr0's ask): dash, shoulder active, level/condition chip.
Open question: the red Juggernaut-like mech appears in frames d at wave 2/5, but the Juggernaut only lands in wave 5 after the uplink (gdd.md:40). Check the capture, not the HUD.

Best HUD: b-perfect-window (carries kr0's layout and adds the timing-ring info). Second: a. Keep c for the shotgun and f as the minimal alternative. No good rail or overheat frame yet.

## ASSET-061 r3 (report)

Rules checked: extract banks what you carried, co-op every pilot banks (gdd.md:40, 422); death loses raid scrap and salvage crate, climb to level 1, parts, upgrades and banked scrap kept (gdd.md:40, 335); contract pays 15 at level 1 (gdd.md:97). Save code is a button, not a text block, in all five. Arithmetic: a 31+6+2=39, b P1 24+15+15=54, P2 16+10+15=41. All correct.

| File | Verdict | Notes |
| --- | --- | --- |
| a-receipt | PASS 0.85 | Five lines, one total, one button, save code hidden behind a button. Contract line says FAILED and "Left on the floor 19 LOST", fine. Save code button is partly overlapped by the draft caption in the corner. |
| b-receipt-coop | PASS 0.80 | One receipt per pilot, shared contract (+15 on both) matches the shared-contract rule, READY 1/2. Matches kr0 "works in co-op". Defect: the caption overlaps the SAVE CODE button. The two receipts have no Perfect-contract link problem. |
| c-receipt-void | PASS 0.82 | Matches death rules exactly: raid scrap 62 lost, salvage crate lost, parts and upgrades kept, bank 142 kept (same bank as the HUD), climb back to 1. Red VOID stamp uses government red on a crew UI element, low-severity palette note. Red is also used for failure in the game's own HUD. |
| d-simple-card | PASS 0.72 | Simple, correct numbers. Layout flaw: the GARAGE button straddles the card's bottom edge and SAVE CODE floats outside the card. "RAID 2 NEXT" is fine (extract opens the next level). Pink FAILED text puts a crew colour on a negative state. No co-op variant. |
| e-stub | PASS 0.60 | Lightest option, drawn over the scene. "Carried out 39" and "Banked 39" are the same number twice, so the stub adds nothing. Loses the "left on the floor" line. Not a fail, a weak alternative. |

Best report: a-receipt for solo, b-receipt-coop for co-op, c-receipt-void for death. They form one set and meet "I like the receipt concept and the simple ones". d is the pick if kr0 wants the plain card.

## Fails
- ASSET-057 d-rail: "PIERCES 3" caps a weapon that pierces every enemy (gdd.md:272).
- ASSET-057 e-overheat: "OVERHEAT" at heat 92, no lock seconds (gdd.md:209, 438).
- Defects to fix across a, b, f (and d, e, c waypoint area): the waypoint pair "40 M / ?0 M" overlaps and is unreadable.
