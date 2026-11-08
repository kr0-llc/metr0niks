# Game feel, build: Hardlight playthrough fixes (look, collapse warning, death burst), 5d2c938

**Verdict: concerns.** Nothing blocks. All five of kr0's asks are met in the captures. Readable, responsive and fair each score at least 1. The sound and motion are unverified (stills only, no audio by ear), so this cannot pass yet.

Basis: captures in `art/hardlight/playtest/2026-11-07-look/` and the verifier's play log (eval-triggered creak). The plan's Player moment and Fun criteria were trimmed from BOARD.md, so I graded against kr0's asks and GDD Destruction and environment.

## Rubric (slice)

| readable | responsive | satisfying | on_theme | fair |
| --- | --- | --- | --- | --- |
| 1 | 1 | 1 | 2 | 1 |

## Findings

**Medium**
- **GF-1. The words come too late.** `HlHud.cs:237` fires "Span coming down!" on `ChunkFall`, so it appears only in `creak-4-falling.jpg`, after the 1.2 s creak. Move it to `ChunkCreak` when the local mech is on or under the piece, with an action line. This is view-only.
- **GF-2. The onset frame is buried.** In `creak-1-caps-break.jpg`, dark shards from the caps' break (40 shards, trauma 0.32) cover the mech and the new amber outline. Thin the near-camera shards, then check with a pillar shot by hand.
- **GF-4. Sound and shake are unverified.** No one has heard the creak, the groan at 0.45 or the snap at 0.85, and no one has seen the 0.26 to 0.52 rumble in motion. The verifier should record one clip with sound, and game-feel should rerun on it.

**Low**
- **GF-3. The red fill tints the whole lower screen** (`creak-3-warning-red.jpg`) and uses the government red, so it can mask red enemy tells. Keep the red outline and footprint (GDD rule) and cap the fill alpha while the mech is on the piece.
- **GF-5. The death burst is at the dead walker 30 m out.** Ask met.
- **GF-6. The mech reads graphite with a pink rim and cyan vents from behind.** Ask met for P1. The per-pilot neon for P2 to P4 has no capture yet, and the vent size 0.28 was not recaptured.
- **GF-7. The sniper reads red with a clear muzzle laser,** and the pad is gone. The captured head is still a box under a flat crest, not canon's hammer head with three eyes; recapture after 9296a8f. Grey blobs at its feet on the roof hide the legs.
- **GF-8. The deck carries its dressing down and lands as rubble.** Ask met on stills; a clip of the fall would confirm it.

## Numbers behind GF-1

A span creaks for 1.2 s. After about 0.25 s to read the warning, 0.95 s is left: 7.6 m of walking at 8 m/s, or 8.8 m with a dash. Escape is possible if the warning reads at once, which is why GF-1 and GF-2 matter.

## Not checked

Audio by ear; motion (shake, the sniper's hop, crouch and slump); all of co-op; a creak from a hand-shot pillar; mech damage when riding a span down; GPU cost.
