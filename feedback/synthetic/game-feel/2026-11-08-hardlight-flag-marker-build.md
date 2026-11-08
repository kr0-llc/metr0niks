# Game feel, build: Hardlight crew Flag (middle click)

**Verdict: concerns (no block).** The slice can stay Done. Solo, the Flag gives kr0 what he asked for: middle click puts up an inked diamond with a word and metres on the same frame (PlayMode test, `flag-verify.png` HERE 69 M at the crosshair), Enemy flags ride their drone (`flag-solo.png` 19 m and 54 m), and nothing about it looks or sounds like Ping (no outline, no ring, no damage text, a falling minor third instead of Ping's rising fifth). The co-op half of the Player moment (my partner hears it, sees orange, turns) has not been seen: there was no two-build run and nobody has heard the chirp. So this cannot be a pass. Fix first: GF-1 (a click near my own flag removes it), GF-2 (two pilots on one target stack into one pin), GF-5 (nothing in the HUD tells a partner the key).

Basis: three captures, the verifier's play log and tests, plus the code. Rules: GDD-D91 (Proposed), BOARD plan "Middle-click callout marker".

## Rubric (whole slice)

| readable | responsive | satisfying | on-theme | fair |
| --- | --- | --- | --- | --- |
| 1 | 2 | 1 | 2 | 2 |

Readable is 1: solo pins read well, but stacked co-op pins and the map flags do not yet. Satisfying is 1 because the chirp is unheard and the co-op exchange unseen.

## Fun criteria

| Criterion | Status |
| --- | --- |
| Shows the instant I click | Met: the echo appears on the same frame (FlagPlayTests 2/2, capture) |
| Readable at 100 m and from the screen edge | Partly: 69 m captured; the 54 px screen-space diamond should hold at 100 m; no edge capture (GF-7) |
| Whose flag at a glance | Solo yes; co-op not seen, and same-target pins stack (GF-2) |
| Three per pilot never clutters | Not seen in a fight; the map already crowds (GF-4) |
| Chirp heard, never nags | Not heard; spam can reach 4 chirps a second per pilot (GF-6) |
| Never mistaken for Ping | Met in the captures and code: a diamond, not a ring, and no target outline |

## Findings

**GF-1 (medium, second, agency, on paper).** `FlagBoard.cs:184` removes my flag on any press within 3 m of it or on the same target. A second drone in a pack (`flag-verify.png` shows two drones rotor to rotor) loses me the first flag and places nothing. Re-clicking a sniper to keep its flag up takes the flag off. Try: limit the 3 m removal to Here on Here, and make a press on the same target refresh its 8 s, removing it only on a quick double press. GDD-D91's wording ("flagging your own flag again removes it") goes to kr0 with the mark.

**GF-2 (medium, second, readability, on paper).** Flagging a partner's target is the natural co-op reply, but the pins draw on the same point (`FlagView.cs:139`) and the later one covers the earlier one's colour. Try a +/-32 px sideways offset by slot for pins that share a target, or one split orange and cyan diamond.

**GF-3 (low, second, readability, capture).** In `flag-solo.png`, HERE 30 M sits inside the crosshair ring, and the ENEMY 19 M words overlap the drone's yellow triangle marker. Try fading my own pins to 0.45 opacity within 70 px of the reticle, and lifting the Enemy words clear of that marker.

**GF-4 (medium, minute, readability, capture).** In `flag-netsight-map.png`, the 34 px map diamond (`NetsightScreen.cs:416`) and its "Enemy" word collide with "REPAIR READY" and sit on red-orange drone pictograms among gold Ping dashes. Try a 44 px diamond, the word beside it with an ink outline, and flags drawn over pod labels.

**GF-5 (medium, campaign, agency, capture).** The raid strip in `flag-verify.png` lists every control but the middle click. A partner who never opens Netsight sees flags all raid but never sends one back. Take J-7 (`design/proposals.md`) in the next `HlHud` claim and add "MIDDLE FLAG".

**GF-6 (low, second, feedback_juice, on paper).** With the 15-tick repeat gap, one pilot can trigger 4 chirps a second at full 0.42. One `ChirpGap` (`FlagView.cs:406`) is shared by both slots, so a partner's flag that lands within 0.12 s of mine stays silent. Try halving the volume of a pilot's chirp within 0.6 s of their last one, and gating per slot. Set the numbers after kr0 listens (J-5).

**GF-7 (low, minute, readability, on paper).** A P2 flag on the screen edge has a cyan arrow with metres, like the cyan pod arrow ("77 M" in `flag-verify.png`). Its diamond, its word and the inner 92 px ring may separate them enough. Check this in the two-build run; if they still blur, try an ink-filled arrow with a cyan rim.

## What holds

- The flag shows on the same frame as the press, and the echo hands over to its frame copy without a second pop. The input delay is never felt (tests).
- A screen-space diamond and Bangers words do not shrink with distance, and the metres change at most 10 times a second, so the label holds steady while the mech runs.
- An Enemy flag lifts with distance and stays on its body close in (J-1 retake). A swell when the target dies says "done" without a second sound.
- 8 s life with a 1.5 s dim, and no blink: long enough to turn and fire at 84 m, short enough to never litter.
- No sim effect and goldens unedited, so fairness is untouched.

## Not checked

The two-build co-op run (partner colour, quieter chirp, echo under delay, N-3 stall). The chirp by ear next to Ping. A flag at 100 m. An edge arrow in a capture. Six flags in a crowded fight. Crate kind. A real human middle click. Reduced effects.

## Hand-off

Architect: GF-1 to GF-7 knobs (juicer for GF-2, GF-3, GF-4, GF-6, GF-7; an `HlHud` claim for GF-5; implementer for GF-1). kr0: GF-1's removal rule together with the GDD-D91 mark, and J-5 listening to the chirp. Verifier: in the two-build run, capture a partner flag on screen and on the edge, both pilots on one target, and one pilot spam-clicking. Queries still owed (no Bash here): `npm run lore:ask "flag marker co-op communication"`, `npm run art:find "HUD edge arrow pod marker"`.
