# Narrative consistency: Hardlight UI S4 strings (plan mode, 2026-11-16)

**Verdict: concerns.** Nothing in the S4 plan breaks canon outright, and kr0's rules hold: Uplink is the one on-screen name, JUGGERNAUT is the only boss name (no WARDEN, no BOSS in a plan string), State red is never pink, no Chop Shop. Six medium and five low findings, mostly wording. Four need kr0.

Brief: `briefs/2026-11-16-hardlight-ui-s4.yaml`. Record: `2026-11-16-hardlight-ui-s4.json`.

## Medium

- **NC-1 DROP IT, and KILL THE BOSS in the GDD** (kr0, open item 9). `BOARD.md:458` "UPLINK CHARGED · DROP IT": "IT" sits next to UPLINK and reads as "drop the Uplink". `design/gdd.md:78` still prints "CHARGED · KILL THE BOSS", which breaks LORE-D8 (no BOSS on screen). The spec already uses "DROP THE JUGGERNAUT" (`hardlight.md:62`).
  Fix wording: **UPLINK CHARGED · DROP THE JUGGERNAUT** in both the plan and the GDD Charge line, and add CHARGING and CHARGED to GDD-D115 (6)'s beat list.
- **NC-2 The PARTS · SPOOKY J tab sells parts** (kr0). Canon `char.dao-mandela:20` says Dao "sells parts". Spooky J (`char.spooky-j:23`) "fits parts, repairs wear, upgrades", which backs FIT, upgrade and repair, but not BUY. The ASSET-056 frame's text is not evidence.
  Options: keep the tab and have lore-writer propose "Dao stocks the shelf, Spooky J fits it"; or keep the tab and make the button **BUY FROM DAO · n**; or label the tab PARTS · DAO + SPOOKY J.
- **NC-3 Dao's canon entry contradicts itself** (kr0). Line 20 says Dao sells parts at the garage counter. Line 24 says Dao "Sells parts at the stall and rebuilds mechs at the garage". NC-2 can't be closed until kr0 says where Dao sells: the counter, the stall, or both.
- **NC-4 The destroyed card's KEPT and LOST lines disagree** (architect). A crate item can be a part (`gdd.md:335`), so "KEPT: every part" contradicts "LOST: ... the crate item". The card also leaves out Netsight unlocks, which the GDD keeps (`gdd.md:124`).
  Fix wording: **KEPT: every part you owned, every upgrade and unlock, n banked scrap**. The LOST line should name the crate item.
- **NC-5 MECH DESTROYED is stamped in State red** (kr0, open item 4). The bible gives red to the State and pink and cyan to the Krew (`bible.md:15-16`). kr0's rule bans pink on State things, not red on crew paper, so this is a call for kr0, not an error.
  Options: State red, read as the State's verdict; crew pink, as built today; or ink black.
- **NC-6 Canon lore is behind GDD-D112** (kr0, a canon edit). `place.extraction-point:30` still says boss first, then a 60 s hold. The plan's line "UPLINK CHARGING n%" under a live Juggernaut follows the accepted 90 s charge that runs during the boss fight.
  Options: lore-writer proposes a fact that points to the GDD and carries no numbers; or strip the order and numbers from line 30 only.

## Low

- **NC-7 "crate unlocks"** reads as a verb and drops the GDD's name. Fix wording: **FROM A SALVAGE CRATE** (or LOCKED · SALVAGE CRATE). Build the hint "Two slots." from the slot count, so it says "Three slots." after the unlock.
- **NC-8 KREW GARAGE · UNDER THE VIADUCT** is grounded (`place.garage:22`, alias "the Krew garage", LORE-D7). Two small tensions remain: a hideout prints where it is, and the header quietly settles the entry's open question "one known address?". Options: keep it, KREW GARAGE alone, or KREW GARAGE · NO ADDRESS (proposed).
- **NC-9 PAID.** The GDD banks scrap; nothing in it is "paid". The stamp only makes sense if Dao's counter buys the haul (canon "buys scrap"), and it can sit next to "Contract: FAILED". Options: keep PAID, a BANKED stamp, or LOGGED.
- **NC-10** The proposed `term.netsight:18` still says "a hand of three" abilities. Lore-writer should update it to powers, two slots plus a third from a crate, and "Supply" (not "Supply drop"). No player string changes.
- **NC-11 NEXT RAID and LEVEL.** LEVEL on the destroyed card is right (the GDD and the title both say level). Keep NEXT RAID · DAO, but head its card with **LEVEL n** so the two words meet once. The other option is NEXT LEVEL · DAO.

## Passed

- The JUGGERNAUT banner and bar; no WARDEN or BOSS in any S4 plan string; the boss bar is red and never pink.
- Uplink in every beat; no "uplink node" or Chop Shop on screen; Upl1nk is not used in S4.
- POWERS · DZ33 (`char.dz33:24`, installs powers); NEXT RAID · DAO (hands out the contract); NETSIGHT POWERS (GDD-D115 (4)).
- The "n INSIDE" radii and exclusions match the GDD Netsight table and the Blackout lore ("bosses resist").
- The solo map marker says YOU, never P1 (`hardlight.md:113`).
- The receipt lines (Kills, Spans dropped, Contract +N or FAILED, Revives, Left on the floor LOST, Salvage crate KEPT), "TAB back to the street", and YOU REACHED LEVEL n · WAVE w.

## Needs kr0

NC-1 (which wording), NC-2 with NC-3 (who sells parts, and where), NC-5 (stamp colour), NC-6 (canon fact update). Lower stakes: NC-8 and NC-9.

## Not checked

Co-op map labels, the CLIMB COMPLETE title, the video content of the title loop, the continents on Dz33's holo table (art), and the built `PlayerWords.cs`.
