# Game feel: op 2 and the harder mobs (build), verdict: block

game-feel, 2026-11-21, build mode, for kr0's sprint item 1 ("Lock in op 2 and the harder mobs"). Evidence: the headless playtester sweep (`feedback/synthetic/qa/2026-11-21-playtester.*`, `runs-2026-11-21/`, repros QA-1 to QA-4), checked against the sim code and GDD-D132, D142, D143, D145 to D147. The data is from a sweep, bots only, with no capture or audio. The bots are weaker than kr0 and fail op 1 too, so I read ratios and mechanisms, not death rates. Record: `2026-11-21-op2-mobs-build.json`.

| Area | Verdict | Why |
| --- | --- | --- |
| Op 2, Foundry Belt | **block** | A Convoy wipe resumes at 30% armour with the truck's damage kept, so every retry is harder than the failure before it. That scores fair 0 (GF-1). Sabotage and the Uplink are concerns (GF-3, GF-4) |
| Smarter mobs (D145 to D147) | **concerns** | Standing still costs 3 to 17x moving, but the camping rule adds about +10% and flags movers (GF-5, GF-6). The walker is a menace headless (GF-7). The Juggernaut is lethal to bots but untested on kr0's complaint (GF-9) |
| Riot Captain (D142) | **pass** | Every tell is read. It is the ace's top wave-3 source (spear 62%), and the ace kills it alone in 12 to 32 s. "Kiter takes 0" measures walking away (GF-8) |

**Rubric (slice):** readable 1 · responsive 2 · satisfying 1 · on-theme 2 · fair 0.

## Findings

**High**
- **GF-1. The Convoy resume is a death spiral.** The ace reached the stop 3 checkpoint with 69 armour and a 903 truck. It came back at 30 armour with a 507 truck, then 430, then 264, and lost (`convoy-ace-4-trace.txt` 31 to 66). 0 of 10 resumes cleared the leg. `RaidConvoy.cs` 309 and 314: `Math.Min(Truck.Armor, Cp.Armor)`, `Revive.Armor`. Fix (changed from the playtester's): each mech resumes at **max(its armour at the checkpoint, the Revive share)**, not full; the truck resumes at **Cp.Armor**; MaxResumes stays 3. This matches GDD's Unknown-stop rule ("the armour the pilot left that stop with"). It reverses exploit-hunter EX-5, so **kr0 accepts and exploit-hunter re-audits**.
- **GF-5. The camping rule barely bites.** Rule on vs off: x0.97 to x1.31. The plan's 2x bar was missed in the 11-19 tuning run too. The ring and tone fire, then little changes: feedback without consequence. Fixing that needs a camping-only effect, for example `CampFireMul` 0.6 on the drones' cooldown at a camper. That breaks D145's "cooldown unchanged", so it is **kr0's call**, and only after GF-6.

**Medium**
- **GF-2. Convoy act 2 is attrition with no solo answer.** The run is about 18 minutes and only stop 6 repairs a mech. The barricade was sized for two mechs (8 s). Solo `BarricadeHp` x0.6 = **420** (not 350). Part of the stall is the bot, which parked the truck 34 m short. Re-run after GF-1.
- **GF-3. A Sabotage plant resets to 0 on any shove.** A ram moves a mech 9.4 m and PlantR is 4 m. Endorse the Convoy's own rule instead of PlantHold 3: **progress persists per site and decays 0.5 s/s**, PlantHold stays 4. PlantHold 3 is the fallback.
- **GF-4. The Foundry Uplink kills in waves 1 to 4**, before the boss wave's snipers ever land (rams and orbs; the ace loses 65 a minute against 38 in the Undercity at alert 3). The playtester's `FoundryUplinkSnipers` 3 to 2 misses the beat and overrides kr0's "Start with 4". **No sniper change.** Probe first: the Foundry at alert 2 with the Furnace draft on and off, against the Undercity at alert 2.
- **GF-6. The camping flag lies to movers.** The ace is flagged 20 to 37% of a raid, with the ring every 7 to 13 s. `CampBox` 14 to **9** (sweep 8 to 10). Pass when movers are under 5% and the camper is over 80% of its standing time.
- **GF-9. The Juggernaut's hurl rarely lands** (0 to 32 armour a run). The bots die to the charge and the leap, which says nothing about kr0's stand-off complaint. No knob now. If kr0 still finds it easy by hand: `HurlEvery` 7 to 5 (**kr0's hand check**).

**Low**
- **GF-7. Two tells for one ram.** After its shove, the walker paws a sprint at a camper 14.7 m away. Gate: `dist > WalkerEngage + 3`. Otherwise the walker is a menace: rams are 21% of a camper's loss, 44 to 48% in the Convoy, 93% of a planting kiter's.
- **GF-8. Captain: no change.** Reject `SpearMax` 45 and `SprintCdElite` 3. The kiter spent 6.4 of 150 s within 40 m of it (closest 27.7 m). A 45 m spear would raise the ace's biggest wave damage source.

## Ranked fixes I endorse

1. GF-1 Convoy resume: mechs at max(armour at the checkpoint, Revive share), truck at Cp.Armor. **kr0**, plus an exploit-hunter re-audit.
2. GF-6 `CampBox` 14 to 9 (architect; gdd-keeper updates the 14 m).
3. GF-3 plant progress persists, decaying 0.5 s/s (architect); fallback `PlantHold` 4 to 3.
4. GF-2 solo `BarricadeHp` 700 to 420 (architect).
5. GF-7 walker camping sprint gate to `WalkerEngage + 3` (implementer).
6. GF-4 Foundry Uplink probe before any knob (architect).

Conditional, kr0's call: GF-5 `CampFireMul` 0.6 (a rule change, after 2); GF-9 `HurlEvery` 7 to 5 if kr0 finds the boss easy.
Rejected: `SpearMax` 45, `SprintCdElite` 3, `FoundryUplinkSnipers` 3 to 2.

## Loop walk

- **Second:** every source has a tell (telegraphed share 0.93 to 1.0). The faults are the false camping flag (GF-6) and the walker's double tell (GF-7).
- **Minute:** a Sabotage plant under fire is a reset trap (GF-3). The Captain fight reads well (GF-8).
- **Raid:** the Convoy's act 1 paces well, with stop clears every 37 to 82 s and a lull after each. Act 2 then crushes a solo pilot, and the resume makes it worse (GF-1, GF-2).
- **Campaign:** armour carries from mission to mission, so a bled Convoy feeds a weak Sabotage. The Unknown stop's repair between them was not measured.

## For kr0's hand pass

Did the boss ever make you leave your firing spot? Did the camping ring ever show while you were moving? Did a Convoy retry feel fair?

## Not checked

Captures and audio (no Unity). Co-op. Op 2 seeds 8 and 9. The truck chip's wording (UX-2). Solo drop sizes in act 2. Chapel repair between missions. Taller roofs. RAG queries still wanted: `lore:ask "Riot Captain spear"`, `lore:ask "Foundry Belt convoy barricade"`.
