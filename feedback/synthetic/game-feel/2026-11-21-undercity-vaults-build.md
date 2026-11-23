# Game feel, build: Undercity vaults and cameras (GDD-D166)

**Verdict: concerns.** Nothing scores 0 on readable, responsive or fair, so this does not block. It is not a pass either: the basis is stills and code, and nothing was played. The sim meets the squad rules as written (cap 5, or 6 for a fresh squad's first drone; no leash for 30 s; walker catch-up 3.5). The risks are pacing and readability. Waves chain on 3 s breathers, so the First Light nudge and every street detour happen with a wave alive. Vaults off the Netsight frame have no pin. The mech hides the door at the payoff. The camera choice is learned only after the breach.

Rubric (slice): readable 1 · responsive 1 · satisfying 1 · on-theme 2 · fair 1.
Brief: `briefs/2026-11-21-undercity-vaults-build.yaml`. Record: `2026-11-21-undercity-vaults-build.json`.

## Fun criteria

| Criterion | Grade | Why |
| --- | --- | --- |
| Find a vault on Netsight in under 10 s | concerns | Only the vaults inside the frame are drawn. "VAULTS 1 OF 4" counts them but does not point (GF-2) |
| Detour 10 to 20 s, never a dead end | mostly | 20 to 40 m works on paper. A 60 m vault takes about 22 s and does not glow from the route (GF-9) |
| Shooting cameras reads as a choice | concerns | The mechanic works (squad of 2 vs 4), but no UI says so before the breach (GF-5) |
| Breach is the loudest non-combat beat | no, as written | Activation outranks it (0.45 trauma, flash 0.3 vs 0.42, no flash), and the burst is hidden behind the mech (GF-3, GF-4) |
| Squad never buries a solo alert-1 pilot, never melts away | letter yes, spirit at risk | The cap of 5 counts only non-wave units. A breach in band 2 stacks on wave 2's 9 units. Drops are unmarked and give no direction (GF-1, GF-7) |
| First Light still teaches in order | concerns | The nudge comes after wave 1 but 1.8 s before wave 2 (the first sniper) drops. Its card and pulse run into the fight (GF-1) |
| Skipping vaults is not punished | pass (rules) | An untouched raid plays and hashes as before. On replays, four vaults are worth about two thirds of a mission: watch with a sweep (GF-12) |

## Findings

**High**
- **GF-1** (raid, pacing): The nudge fires 1.2 s after wave 1 clears. Wave 2 drops at 3 s, and opening Netsight braces the mech. Fix: move the nudge to the Uplink walk (wave 4 clear, no timer) and point it at the podium vault. Or shorten the card to 1.7 s and word it "after this wave". Rule option for kr0: at alert 1, a breach during a live wave calls drones only.

**Medium**
- **GF-2** (minute, readability): Netsight has no pins for vaults off the frame. Fix: an edge chevron with metres for each shut vault. While the nudge pulse runs, open the map framed on the pulsed vault. Keep the pulse clear of the power cards.
- **GF-3** (second, juice): The mech covers the door during the hold and the breach, and the burst was never captured. Fix: while holding, ease the lens 2.5 m sideways and 1.5 m up. Bias the cube spray along the door normal. Video owed.
- **GF-5** (minute, agency): Make the price visible. Add a prompt sub-line "SQUAD 4 · 2 CAMERAS" that drops as cameras fall, a 1 s "CAMERA DOWN · SQUAD -1" card, and a legend line "CAMERA: +1 WALKER".
- **GF-7** (minute, fairness): The squad lands out of sight with no direction. Fix: a 2 s State-red edge tick per squad drop and a ping on Netsight.

**Low**
- **GF-4** (raid, juice): Reword the criterion to "loudest beat before the Uplink", which the build already meets. If kr0 wants it literal, add a 0.15 flash to the breach.
- **GF-6** (second, readability): The squad card at y -250 overlaps the REPAIR edge arrows. Move it to y +200, 600 px wide.
- **GF-8** (raid, readability): The seal at activation is silent. Fix: one "VAULTS SEAL AT ACTIVATION · n LEFT" when the Uplink lights, plus a sub-line on the terminal prompt.
- **GF-9** (minute, pacing): Cap the street offset at 45 m, or raise GlowR from 40 to 60 m.
- **GF-10** (second, readability): On Netsight, grey and dash a cracked or sealed vault's watch lines, and back the CRACKED/SEALED label with paper.
- **GF-11** (second, readability): Up close, the camera cone becomes a red wash. Fade it under 10 m, or draw only its rim.
- **GF-12** (campaign, reward): Sweep First Light with 0, 2 and 4 vaults before op 2. If four always wins, cut StreetCubes from 10 to 8.

## Evidence used

Captures in `art/hardlight/playtest/vaults/`: before-street, door and netsight; after-street, door, hold, breach, cracked and netsight. Code: `Sim/RaidVaults.cs`, `Runtime/Feel/VaultFx.cs`, `FeelCues.cs`, `Ui/NetsightVaults.cs`. Design: GDD The mission and Netsight, and the BOARD plan with its implementer and juicer notes.

## Not checked

- Anything played: hold, breach, squad fight, co-op pair.
- Heavy and plasma breaches in motion.
- Reduced effects.
- The Dz33 line (not written yet).
- RAG queries (no Bash): lore:ask "State vault", "response squad"; art:find "vault door", "State camera".

## To reach pass

1. Fix GF-1, GF-2 and GF-5.
2. The verifier sends a short video of a hold breach and a pile-bunker breach, plus one played First Light run that breaches the band-2 vault.
