# Critic: Hardlight UI mockups round 3 (r2 folders), 2026-11-16

Checked against design/gdd.md (2026-11-15 rewrite), lore (cast: Dao Mandela, Dz33, Spooky J, the player; no other named pilots) and kr0's notes. All art is draft, not canon.

## ASSET-055 drop splash
- a-one-map: FAIL (fixable). "Twist: None this raid" contradicts gdd.md:99 (each level draws one twist; the table at :115-119 has no "none"). "SPACE TO DROP NOW" is dark text on a dark bar, overlapped by the progress bar, unreadable. Otherwise numbers match (Full combo +15 = L1, Scrap storm +30% / one more drone, gdd:107,113). One map, matches kr0's note.
- b-route: FAIL. Invents band names Street, Deck, Terrace (gdd.md:61,404 and hardlight.md:36 name only Undercity and podium). The route graph maps raids 1-5 onto bands, but bands are the five stages inside one raid (gdd:48,61), so "Raid 3 = Street" is wrong. UPLINK label clipped ("UPLI"), UNDERCITY collides with its node. Background is a container port: not the one district (kr0: "only 1 map").
- c-dao: FAIL. Background is a foundry (second map, against kr0's "only 1 map"). Dao portrait shows short hair and a headlamp; canon is cornrows (lore/characters/char.dao-mandela.md:19). Numbers fine (Wrecking crew 400 blocks +21, Heat wave 30% / 15%, Elite on wave 4).
- Best: a-one-map, after the twist and the bottom-right text are fixed.

## ASSET-056 garage
- a-right-panel: FAIL. Plasma cutter is listed under ARM R with Rail rifle, Shotgun, Minigun; it is an Arm-L heavy (gdd.md:276; Arm-R is the light gun, :270-272). "4x damage to buildings; cut a pillar, drop the block" is not in the GDD (:276 says "cuts through buildings fast"). Caption bar covers part of DROP IN. Fixed layout is otherwise close to today; "Netsight powers" wording right, no compare screen.
- b-bottom-shelf: FAIL. Same Plasma cutter / Arm R error, same invented "4x". Caption covers the REACTOR tab and the Rail rifle name and price (unreadable). Good: mech gets the screen.
- c-mech-callouts: FAIL. Same Arm R error. Next-raid card is cut by the caption (Condition line unreadable); DROP IN overlaps BUY. Callouts on the mech are a real new option.
- d-powers: PASS, 0.85. Blackout Mk II 34, Decoy Mk I 25, Supply 50 locked by crate, Trace R 20 always on, upgrade 70 for Mk II to III all match gdd:234-243. Large empty area at the bottom of the panel is the only taste note.
- e-save-code: PASS, 0.8. "Save code" behind a button, copied state, "paste it on the title screen" is not stated in gdd:128 (resume code in the garage), low risk. Copy omits upgrades and records that gdd:128 says the code carries.
- Best garage layout: none clean; c is the most different, a the safest. All three need the slot fix. Note the mech paint reads "KRO" (letter O) in all garage frames; brand rule wants kr0 (CLAUDE.md Brand). It is in the real capture, so flag only.

## ASSET-057 raid HUD
- a-stack-left: PASS, 0.75. Armour and heat bars plus Bandwidth with ticks (10 segments) together top-left, no card at the bottom, powers listed with Mk I costs 40/25/20 (gdd:240-243), Heat wave chip, real frame. Miss: spec promises triangle markers at power costs; none are visible.
- b-bottom-left: FAIL (kr0 note). Bars sit on a translucent card bottom-left, which is the flat card kr0 disliked; the powers row is half hidden by the caption. No cost markers.
- c-boss: FAIL. "KILL IT TO CHARGE THE UPLINK" contradicts gdd.md:78 (the zone charges from activation alongside the fight; "CHARGED, KILL THE BOSS" only at 100%). Boss bar and bars otherwise good. Waypoint labels "40 M ?0 M" overlap (from the capture).
- d-reticle: FAIL. HUD says WAVE 2/5 with a Juggernaut on screen (Juggernaut is wave 5 only, gdd:58). Unlabelled armour and bandwidth bars float over the enemy; heat is an unlabelled bar beside the reticle; hard to read.
- e-combat: FAIL. Toast "HEAT 80% EASE OFF" while the heat bar shows 44. Otherwise a-stack-left layout, readable under pressure.
- f-coop: FAIL (name). "P2 KAI": no such character in lore (lore/bible.md cast; lore/style.md needs a lore entry for a new proper noun). Layout (partner armour under yours, boss bar, ticks) meets kr0's note; rename to "P2" and it passes.
- Best: a-stack-left (c-boss layout is the best boss variant once the line is fixed; f-coop for co-op once the name is fixed).

## ASSET-059 Netsight
- a-today-cleaned: PASS, 0.7. Today's map, Bandwidth with ticks in the header, three power cards with costs, "7 inside". Flaws: old "MOUSE AIM 1 2 CAST / R TRACE" card kept (omits Ping, which the footer states elsewhere in b/c); cards are not very big; "READY" label half hidden.
- b-cursor: FAIL. Tooltip says "CLICK OR 1 TO CAST": a click-cast is not in gdd.md:235 (1, 2, 3 at the cursor). "2 WALKERS inside" while the dashed circle covers the drone cluster, not the walkers. Bandwidth card overlaps the old controls card (garbled "MOUSE" behind it); caption overlaps the key line.
- c-paper-frame: FAIL. Bandwidth meter is gone (gdd.md:221, kr0's ticks). Power cards clipped off the left edge, compass clipped at the top, caption overlaps the key line.
- Best: a-today-cleaned (fix the legend card); b's cursor idea is worth merging after fixing the cast text.

## ASSET-061 report
- a-simple: PASS, 0.85. Contract failed costs nothing, 19 scrap left on floor (gdd:80,107,443), save code behind a button, simple. Save code button floats outside the panel.
- b-coop: FAIL (name only). "P2 KAI" invented. Contract Full combo +15 each correct (gdd:107), two pilots side by side, Ready 1/2. Fixed name gives PASS 0.8.
- c-destroyed: PASS, 0.8. Matches gdd:40 (lose raid scrap, climb back to level 1) and :443. Large empty space in the panel.
- d-coop-one-down: FAIL. "P2 destroyed in wave 4: banks nothing, +0" contradicts gdd.md:80 (if anyone extracts, every pilot banks the scrap they carried, down or not). Also invented name KAI.
- e-strip: FAIL. Background frame shows the Juggernaut alive, but Extract needs it dead (gdd.md:80). Waypoint garble "40 M ?0 M".
- Best: a-simple (solo), c-destroyed (death), b-coop once renamed.

## Fail list by file
- ASSET-055: a (twist none, unreadable prompt), b (bands, second map), c (second map, Dao look)
- ASSET-056: a, b, c (Plasma cutter under Arm R, invented 4x, overlaps)
- ASSET-057: b (flat card), c (charge line), d (wave 2 with boss, unreadable), e (heat 80% vs 44), f (Kai)
- ASSET-059: b (click cast, count mismatch, overlaps), c (no Bandwidth, clipped)
- ASSET-061: b (Kai), d (down pilot banks nothing), e (live boss at extract)
- Passes: 056 d, e; 057 a; 059 a; 061 a, c.
