# Garage audit, 2026-11-20 (architect, read-only pass)

Task (kr0, 2026-11-20): "the garage experience to be fully completed, animated scene, UI improvement, no missing items, QA of the UX ... tease also the other frame choice. just label it as Not yet available but show the frame art in the selector."

Read: `unity/Assets/Hardlight/Runtime/Ui/GarageScreen.cs`, `Runtime/Garage/{GarageStage,GarageCrew,GarageMech}.cs`, `HlGame.cs` (garage entry and camera), `Runtime/Feel/UiFeel.cs` (garage hooks), `Core/Campaign/Parts.cs`, `Resources/HlItemCards/`, GDD "## Garage" and "The campaign", `design/prototypes/hardlight.md` "Menus, garage and HUD screens", `art/specs/ASSET-043`, `lore/places/place.garage.md`. No build was run: positions below are from the code's 1920 x 1080 reference numbers, not a screenshot. The playtester's screenshot pass should confirm them.

## Top 10 (most player-visible first)

1. **Buying and fitting feel like nothing.** `GarageScreen.OnFit`, `OnSelect` and `GarageMech.OnShown` are declared "the juicer's hooks" but nothing subscribes to them (grep: no `+=` anywhere). A buy gives the generic button click, the label flips and the scrap number jumps. No register sound, no scrap count-down, no flash on the card, no clamp or spark on the mech, no crew reaction. The success line is set to "" (`Done`). This is the core moment of the hub, and it is silent.
2. **The bay is mostly a still life.** Static: the gantry trolley and hoist, all six neon tubes (no flicker or hum), the three hologram screens (no scrolling lines), the roller shutter, cables, the mech itself (`b.enabled = false`: a still pose, it only sways on the turntable). There is no steam, no particle sparks (the welder's "spark" is one scaled ball), no dust in the light shafts, no rain or traffic beyond the cut-away. Only five block figures move, with rigid arms. The title loop (ASSET-052) promises a living diorama, and the garage doesn't keep that promise.
3. **The named crew are not there.** The tabs read PARTS · SPOOKY J, POWERS · DZ33 and NEXT RAID · DAO, and canon lore (`place.garage`) says the hub holds Spooky J's bench, Dz33's rig and Dao's counter. The bay has five anonymous figures and none of those places. The tabs have no face either, although the comms portraits (`Resources/Ui/Portraits/{spooky-j,dz33,dao-mandela}`) already exist.
4. **15 of 22 part cards are hatched.** Card art exists only for mk2, mortar, nanite, plasma, rail, vent and winch. Missing: minigun, shotgun, pile, buster, cryo, magnet, uplink, jets, strider, treads, composite, slag, mk1, mk3, fusion. ASSET-043 lists 14 and omitted **uplink** (fixed in the spec today: 15). Even the existing art reads tiny: the 3:4 portrait card is squeezed into a 214 x 100 landscape box with `preserveAspect`, so the part shows about 75 px wide.
5. **The cards hide the numbers a player shops by.** No rarity mark (the GDD sells 22 parts "in three rarities"), no Mk level on owned weapons (only the UPGRADE button's label says it), and no wear. Repair shows one total, but nothing says which part is worn or how much (`OwnedPart.Wear` is never shown).
6. **No frame selector.** kr0 asked for one: the Breaker selected, the Longshot shown with its canon art, greyed and labelled NOT YET AVAILABLE. The GDD keeps frames Planned (Campaign, "Frames and a simple kit": "chosen in the garage before each op").
7. **Entering the garage is a hard cut.** From the title loop (a video) to the live bay's front pose there is no camera move, no wipe and no beat (`HlGame.ShowGarage` then `CameraFor`). The title's animation language (slow push, neon breathing) stops at the door.
8. **Keyboard and controller navigation are thin.** Esc works: it closes a tab, then leaves. Nothing else has a key: no Q/E or 1-3 for the crew tabs, no arrows or Tab for slots and cards, no Enter for the action button. `Refresh` destroys and rebuilds every card on each click, so any focus or hover state is lost. The Shoulder slot has 6 cards (Empty plus five) in a window that fits four, with no arrow, scrollbar or fade to show that more cards scroll.
9. **First-visit overlap.** On a new campaign the tip strip (`HintBack`, centre y 400, 56 high: 372 to 428) and the status strip (`StatusBack`, y 358, 40 high: 338 to 378) both show ("NEXT: FIRST LIGHT · ALERT 1"), overlapping by about 6 px across x -790 to -440. The overlap test in `HardlightUiBuildTests` checks the holo and the note, not these two.
10. **Gaps against the GDD and lore.** The Collection screen has no garage button (GDD-D140, built behind its defaults, says "a button on the garage; also from the title"; the gdd-keeper flagged it). The LOCKED state of the action button (GDD Garage, `hardlight.md`) is never produced by `ActionLabel`, because no part is locked today. Two wall tags name places with no lore entry (NEO-SCRAP, THE SCRAPYARD; `lore/style.md`: "A new proper noun needs a lore entry"). HACK THE PLANET is a real film's line.

## Everything else found

**Missing items and states**
- No ambient sound bed for the bay (room tone, rain on the viaduct, welder crackle, crane hum); only the music cue `MusicCue.Garage`.
- No distinct buy, fit, upgrade or repair sound: every button plays `UiConfirm` or `UiClick` (`HlUi.Button`).
- `SlotIcons` (six ink pictograms) is built and tested but not used: the slot tabs are plain words.
- `GarageScreen.Initials` is dead code.
- The mech has no idle (lamp pulse, vents, a servo twitch) and no reaction when a part goes on.
- When the selected part changes, the bay camera nudge (`GarageMech.CamNudge`) moves toward the slot, but nothing points at the part on the mech (no highlight or ring).
- After a raid with a crate item, the slot tabs show no NEW dot. NEW shows only on the card, so the player has to open each slot to find it.

**Rough UX**
- The POWERS holo (1000 x 400 at y 170) covers the middle of the bay, including the mech's upper body. That is acceptable for a holo, but it should be translucent enough to read the bay through it.
- The DROP IN button sits above the shelf on the right, with Dao's note to its left on NEXT RAID. The tab colour is the only cue that the shelf has gone.
- `msg` (the error line) is pink on cream at 22 px, under the action button. A failed buy does not draw the eye.
- On NEXT RAID the seed field's placeholder "blank = random" is lowercase; every other label is caps or sentence case.
- The DEV chip at x 700 sits between SAVE CODE (ends 600) and BACK (starts 808). The fit is fine, but it has never been checked by eye (BOARD).
- **Co-op:** the garage shows nothing about the partner (no name, no ready state, and their mech is not in the bay). The GDD says "both pilots shop, then both ready up", and the only cue is BACK TO LOBBY. This is deferred (it needs lobby state in the garage): see the proposal note in the plan.

**Things that work and should stay**
- The live preview of the selected part on the mech, with six cached builds.
- The three-bar stat preview with change chips.
- The one-button action words.
- The read-only refit message mid-op.
- Esc closing a tab before it leaves.
- The tab slide and the holo flicker in `UiFeel`.
