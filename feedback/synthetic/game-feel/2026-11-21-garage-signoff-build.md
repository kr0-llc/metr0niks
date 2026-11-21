# Game feel: garage sign-off (build, 39c37851)

**Verdict: concerns.** Nothing blocks: no zero on readable, responsive or fair. Fix GF-1 and GF-2 before kr0 signs off. The rest can be polish.

Basis: in-play captures 46 to 59 and the 30 s video sheet (muted), plus the verifier's play notes. Graded against the Player moment and Fun criteria in `archive/board-2026-11-21.md` (lines 543-544, 582-588) and the Garage bullet in `design/prototypes/hardlight.md`.

## What works
- **Beats land.** A pick squashes the tile. A buy counts the chip down (240, 234, 196 across 46 to 48), moves FITTED to the new tile in teal and fades OWNED out (47). A fit throws sparks at the slot (48, 50, video at 5 s). Every tile beat in `GarageMotion` ends by 0.25 s, and the stagger ends at 0.24 s.
- **Reduced effects** (56): 50 ms after a buy the frame matches the resting frame, and the teal FITTED pill and the BOUGHT line are still shown. The colour cue stays.
- **Keys** (55, verifier): W and S step through parts, A and D change slots, and Enter buys and fits in one press.
- **The mech is clear of every panel at 16:9 and 16:10**, and the item art fills the cards, as kr0 asked on the desk.
- **The wording is fair**: prices, NEED 101 MORE and the stat changes (+15 heat, +10 power) show before you buy.

## Rubric (whole screen)
| readable | responsive | satisfying | on-theme | fair |
| --- | --- | --- | --- | --- |
| 1 | 2 | 2 | 2 | 2 |

## Findings
- **GF-1 (medium, fix): long slot-tile names shrink to 12.** `TileNameMin = 12` (GarageScreen.cs:416) is about 8 px at 1280x720. CRYO-VENT HEATSINK and STRIDER SERVO-LEGS are hard to read in 52 and already small in 54. Try 18 with a second line allowed, or short tile words.
- **GF-2 (medium, fix): the 21:9 framing.** The mech's feet leave the frame and the key line is drawn on its legs (53, 50). This breaks "nothing covers the mech". Keep the 16:9 vertical framing at every aspect, or move the key line below the platform.
- **GF-3 (medium): eye path.** The solid pink DROP IN bar outshouts the pale pink face of the picked card, so the screen reads mech, DROP IN, card instead of mech, card, DROP IN (54). Make the pick stronger (thicker rim, picked card resting at 1.03, other card art dimmed) and confirm with a timed 2 s glance test by the playtester.
- **GF-4 (low): the BOUGHT/FITTED line spills past the panel** for long names (59). Its pop is 1.35x for 0.3 s (GarageFx.cs:437), over the 0.25 s cap. Fit the line to its pill and try 0.2x over 0.2 s.
- **GF-5 (low): DROP IN shows no hover change** (59 against 54). On a bright pink, a 1.15 tint times 1.3 clamps to the same colour. Try scale 1.03 plus an ink rim.
- **GF-6 (low): the drag-turn hint disc sits on the mech's arm and leg** (54, 51). Move it to the platform rim and hide it after the first drag.
- **GF-7 (low): FITTED and EMPTY SLOT look like pressable teal buttons**, while the key line still says ENTER FIT (49, 54). Draw the states outline-only and have the key line follow the button's action.

## Not checked
- The POWERS and NEXT MISSION tabs: no captures of them.
- Sound: every capture is muted.
- Beat timing from frame-timed logs: timing comes from the constants and mid-beat frames.
- The title push-in, and a capture next to the title poster.
- Co-op, gamepad and the Longshot deny click.

All knobs are listed in the JSON. Every finding routes to the implementer except GF-3, which goes to the architect.
