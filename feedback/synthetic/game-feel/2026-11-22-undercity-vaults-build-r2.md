# Game feel, build round 2: Undercity vaults and cameras (GDD-D166, main dbc9fe7b)

**Verdict: concerns.** No block: nothing scores 0 on readable, responsive or fair. Of round 1's three pass blockers, two now show in captures: Netsight's off-frame chevrons with metres (round 1 GF-2) and the squad's red edge tick (round 1 GF-7). The First Light nudge is fixed in code only (round 1 GF-1). The camera price (round 1 GF-5) and the squad call-out are both built as State-red text on dark, and neither can be read in the captures. Netsight also shows an unexplained amber zig-zag in the vault colour. Fix GF-1 to GF-3 below and this is a pass.

Rubric (slice): readable 1 · responsive 2 · satisfying 1 · on-theme 2 · fair 1 (round 1: 1/1/1/2/1).
Brief: `briefs/2026-11-22-undercity-vaults-build-r2.yaml`. Record: `2026-11-22-undercity-vaults-build-r2.json`.

## Fun criteria

| Criterion | Round 1 | Round 2 | Why |
| --- | --- | --- | --- |
| Find a vault on Netsight in under 10 s | concerns | mostly | Amber chevrons with "VAULT n M" show in after-netsight. Not timed. The amber zig-zag competes with them (GF-3) |
| Detour 10 to 20 s, never a dead end | mostly | pass (paper) | GlowR is now 60 m, so every street vault glows from the route |
| Shooting cameras reads as a choice | concerns | concerns | "SQUAD 4 · 2 CAMERAS" is built, but it is 26 pt red over a red façade stripe and cannot be read (GF-2) |
| Breach is the loudest beat (before the Uplink) | no | concerns | The criterion reword was skipped. The lens ease does not clear the door, and the burst is still not on video (GF-5) |
| Squad never buries a solo pilot, never melts away | at risk | concerns | Edge ticks and Netsight pings landed. The call card cannot be read under the REPAIR labels (GF-1). The mid-wave stack has not been played (GF-6) |
| First Light still teaches in order | concerns | pass (paper) | A 1.7 s card that says "after this wave", with the pulse held for the next lull. Not played |
| Skipping vaults is not punished | pass | pass | Unchanged |

## Findings

**Medium (to reach pass)**
- **GF-1** (second, readability): "RESPONSE SQUAD INBOUND · 4" is GovGlow text on a dark card (0.17, 0.16, 0.24) and sits under "REPAIR 49 M" and "REPAIR 50 M". Fix it the way MissionHud does: a card filled in GovGlow, with white or Bone text at 34 pt. While the card shows, dim any edge-arrow labels inside its rect to 30%. Moving the card again will not help, because the pod arrows go wherever the pods are.
- **GF-2** (minute, agency): Put the price sub-line on an ink chip (0.85) in Bone at 30 pt, with only "SQUAD n" in red. Show it from 12 m while any camera stands, not only inside the 4 m reach, so the player sees it while the cameras are still worth shooting.
- **GF-3** (minute, readability): Netsight shows a wide amber zig-zag along the bottom street and a thin amber diagonal. Nothing in NetsightVaults draws a zig-zag. Find its source with the vault layer off. If it is not vault information, take it out of amber, which on this map means vault and Elite.

**Low**
- **GF-4**: the "VAULTS LEFT 3" card has pale grey text on paper. Use Ink for the text and amber for the number.
- **GF-5**: in after-door the mech still covers the plate. Raise EaseSide from 2.5 m to 3.5 m and pick the side that clears the door. The cube spray along the door normal (sim) stays with the architect. A video is still owed.
- **GF-6**: the nudge fix and the breach-in-a-wave stack have not been played. The scripted run breached at "WAVE 1/4 · 4 LEFT", so 4 squad units landed on 4 wave units. Owed: one played First Light run that breaches band 2 once with cameras up and once with cameras shot. If that run shows deaths, round 1's rule option (alert 1, drones only during a live wave) goes to kr0.

## Evidence used

Captures (verifier, 2026-11-22, scripted input): `art/hardlight/playtest/vaults/after-door.png`, `after-netsight.png`, `after-breach.png`. Code: `Runtime/Feel/VaultFx.cs` (lines 34 to 59, 380, 436, 491), `VaultFx.Hud.cs` (lines 41 to 48), `Runtime/Ui/NetsightVaults.cs`, `Runtime/MissionHud.cs:320`. Also the BOARD juicer fix batch and verifier note, and the round 1 report.

## Not checked

- A human-played run, a timed Netsight find, and video of the breach in motion.
- The CAMERA DOWN and VAULTS SEAL cards, the CAMERA legend row, and round 1's GF-10 and GF-11 (no capture shows them).
- Co-op, reduced effects, the Dz33 line, and the GF-12 sweep.
- RAG queries (no Bash): lore:ask "State vault", "response squad"; art:find "vault door", "State camera".

## To reach pass

1. Fix GF-1, GF-2 and GF-3, then recapture after-door, after-breach and after-netsight.
2. One played First Light band-2 breach (GF-6). A short breach video lifts satisfying from 1 to 2, but it is not needed for pass.
