# Garage rework hands-on playtest, 2026-11-20 (playtester, single player, no combat sweeps)

Shots: `art/hardlight/playtest/2026-11-20-garage-rework/` (r01..r41, jpg). 1920x1080 unless noted; 1920x1200 and 2560x1080 once each. Sandboxed campaign, audio off, Editor left out of play. ~25 min.

## Verdict
- **Feel:** good. Clicks answer inside 100 ms (buy, fit, upgrade all show in the 100 ms capture), the turntable drag is weighty (540 px drag = ~238 deg, no rubber-banding) and the recenter is a smooth ease-out of ~0.5 s that never yanks. The weakest feel moment is a refused action (Longshot click) which breaks the layout.
- **Layout:** reads, and is nearly final. The eye path mech -> picked pink card -> pink DROP IN works in about 1.5 s. Fix before calling it final: the stuck Longshot tile, the leader line through the mech, tiny feeds, invisible keyboard focus on cards, the clipped toast and scroll arrow.

## Top 10 findings
| # | Sev | Shot | What a player feels | Fix (file, owner) |
|---|---|---|---|---|
| 1 | High | r20, r21, r22b, r32 | Click NOT YET AVAILABLE Longshot: the tile jumps ~75 px left over Breaker and STAYS there (still there after switching tabs and after a raid round trip; a fresh garage is fine, r01). Breaker's name is half covered; looks broken. Also no text says why it is refused (only a shake). Breaks: agency, tell for a refused action. | `GarageFrames.cs` (deny shake does not return to rest; reset anchoredPosition in the tween's end and on Rebuild) and show a one-line toast "LONGSHOT: FRAMES ARE NOT BUILT YET" (implementer for the bug, juicer for the shake curve) |
| 2 | High | r01, r03, r07, r15 | The one leader line is a long diagonal/horizontal slash from the tile column across the whole mech body and the "KRO" sign, ending in a small ring that often floats beside the part (r07: ring under the rail, not on it). It points to the slot but cuts the hero silhouette. It helps once, then clutters. | `GarageScreen.cs` / `GarageFx.cs`: draw the line behind the mech (UI under mech, or fade the middle third), end it on the part's screen point with a dot on the part; or an elbow (horizontal then short vertical) that stays in the dark left margin. Layout (implementer) |
| 3 | High | r01, r17, r33 | The three crew feeds (~140x95 px, top right) are the only way into POWERS and NEXT MISSION. Faces are unreadable at 1080p and the picked feed's label is pink on pink and clipped (r17 "NEXT MISSION" cut by the tab edge). They read as "small TV thumbnails", not as three people you go to. Q/E and 1-3 are not shown anywhere. | `GarageScreen.cs` feed layout: 1.5x size (about 210x140), label on a dark strip with key hint "1 / 2 / 3", selected state = bright cyan frame not pink text. Layout (implementer); live scan-in on switch is juice |
| 4 | Medium | r19 | Keyboard-only: arrows move focus (DROP IN -> card rows -> slot tiles -> feeds) but the focused card shows NO ring (only feeds and tiles do), and Enter on a focused row was not seen to select it before the list scrolled. You cannot tell where you are on the card list. | Add a focus outline to the part card prefab (`GarageScreen.cs`); focus should also preview (select on focus) so arrows feel like browsing. Implementer |
| 5 | Medium | r07, r09, r10, r12 | Result toast ("BOUGHT / FITTED / UPGRADED / NOT ENOUGH SCRAP") is tiny teal or pink text jammed on the panel's bottom edge, 12 px, low contrast, half under the border. Success is carried by the card flipping to FITTED, which is good; the refusal text is easy to miss. The scrap counter did not visibly pulse on spend. | `GarageScreen.cs` message label: move above the button row, 20 px, dark chip. Juice: scrap counter punch and red pulse on "NEED 57 MORE" (juicer, `GarageFx.cs`) |
| 6 | Medium | r15, r19 | Scroll hint "V" sits on the third card's corner and covers the price (175, 35 cut off to "3"). The list shows 3 of 4+ cards with no scroll bar and no count, so a 4th part is invisible until you try. | `GarageScreen.cs`: move the arrow into the panel margin, add "1/4" text or a thin scroll bar. Layout (implementer) |
| 7 | Medium | r01, r03, r10 | Stat bars barely move between parts (minigun vs rail: ~2 px) and the delta numbers (-4, +15) sit 100 px right of the bars; no bar shows a "current vs preview" ghost. A buyer cannot tell if the part is better. Legs and Core cards have no stat line at all (Jump-jets, Strider, Siege treads show only a name). | `GarageScreen.cs` stat block: draw the preview as a pink segment over the current bar, put delta next to its bar; give every part card one line of numbers (data in `RulesProfile`/part defs). Layout |
| 8 | Medium | r16 | POWERS: the left column (frame, slots) vanishes and the bay re-frames; tiles are readable but "SUPPLY / FROM A SALVAGE CRATE" is dim and clipped, the help text mixes "UPGRADE 35" in the sentence and "BLACKOUT Mk II: 40 > 34" appears with nothing selected. A first-timer does not know which power the upgrade applies to. | `GarageScreen.cs` powers view: default-select power 1, dim copy fix, put UPGRADE inside the selected tile. Implementer |
| 9 | Low | r17, r33 | NEXT MISSION card is a tilted paper note with 11-13 px body text (seed, twist) and sits over the ghost "SCRAP" wall sign. It says what to do but is hard to read at a glance; with no op the card says "Pick an op at Dao's counter" and a large empty dark area stays below. | Text size +30 percent, un-tilt or tilt less; same file. Layout |
| 10 | Low | r01 | DEV chip and "METRONIKS REFIT B" sign are cut by the data column (sign text clipped). Stat names (ARMOUR/SPEED/HEAT) are the same size as the page heading, louder than the card names. | Art/camera framing (juicer) and `GarageScreen.cs` type scale |

Aspect checks: 1920x1200 (r40) fine, everything anchored, a little more bay at the bottom; 2560x1080 (r41) fine, UI stays in a centred 16:9 band and the bay fills the sides (the "KREW" wall art reads as intended). No overlap found at either.

## Other checks (yes/no)
- Mech, picked card and DROP IN seen together without cover: yes (r01). DROP IN reads CITY MAP with no op and DROP IN with one (r01 vs r32): clear, and after the raid round trip the strip says "OP 2 FOUNDRY BELT . STEP 1/5 . ALERT 2" (good).
- Slot tiles read at a glance: yes (art + slot name, picked = solid pink). SHOULDER shows a generic helmet glyph even when empty; Core also a generic disc (r01): they read as "unset", fine.
- Brackets: they follow and help (frame the hero), no clutter. They shift scale a little each pick, which looks alive.
- Drag: a real drag worked (r13). The mech rests with idle sway paused while turned; picking a slot returns it to face the lens in ~0.5 s (r14). One thing: the mech bobs up/down about 12 px during the return.
- Esc from the city map goes back to the garage (r26); Esc from the garage goes to title. Not tested further.
- Drop in once and abandon: works (r29, r30, r32). Pause screen correctly lists "LMB Rail rifle" after the fit (r30): good feedback loop.
- Wear and repair: badge WORN 60%, REPAIR 87 button appears (r11); small but readable. Repair price 87 spent correctly (153 -> 66).

## Best and worst moment
- **Best:** buy the Rail rifle. The scrap drops 450 -> 258, the card flips to pink FITTED, the long rail barrel swaps onto the mech and the mech turns to show it (r04, r07). Cause, effect and a visible new silhouette in one beat.
- **Worst:** clicking the greyed Longshot (r20-r22). It slides over Breaker and stays broken for the whole session, with no words.

## Juicer list (once layout is final)
1. Longshot deny: short shake that settles to rest, red "NOT BUILT YET" chip, soft error blip (`GarageFx.cs`).
2. Scrap counter punch up/down on spend and a red shake on "NEED N MORE".
3. Card flip: a 2-frame white flash and stagger on the new FITTED state; part "snap" on the mech with a small dust ring on the bay.
4. Feed switch: scanline wipe, 2-frame static on the new feed, voice blip per crew member.
5. Leader line: draw-in over 120 ms from the tile, dot pulse at the part; fade when dragging.
6. Drag: add slight angular inertia (coast 200 ms after release), a soft snap or detent at front view; show a "DRAG TO TURN" hint for the first 5 s only.
7. Recenter: remove the vertical bob, keep the ease-out.
8. UPGRADE: Mk badge count-up, bar fill animation rather than a pop.
9. DROP IN: idle pulse while an op is picked and nothing else is needed; a held-down charge (hold to confirm is not needed).
10. Brackets: tighten onto the picked part when a slot is chosen.

Not done (not in brief): kiter/ace passes, raid combat, itch go/no-go (garage only).
