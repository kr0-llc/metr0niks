# Playtester: op 2 (Foundry Belt) and the smarter mobs, 2026-11-21

kr0's sprint item 1 ("Lock in op 2 and the harder mobs"); kr0 lifted the no-autopilot rule for this sweep. Headless .NET 8 harness on the deterministic sim (Core, Sim, Gen from the repo at this commit), one pilot. **Hands-on pass: not run, no Unity in the cloud; kr0 plays by hand.** So no screenshots and no UI/UX checklist from the screen; every number below is a bot, and the bots are weaker than kr0 (the bot ace dies at level 1, kr0 does not): read the ratios between styles, not the death rates.

Pilots (`unity/Assets/Hardlight/Tests/QA/QaOpPilot.cs`, probes in `QaOpProbe.cs`): **camper** (stands and fires while anything is in sight, never dashes; walks only to the objective), **roof** (the camper on the 14 m block at (76, 262), HlTune.Seed's Undercity), **kiter** (never fires, the QaMover's dodging), **ace** (kiter feet plus the optimizer's hands and garage). Strike and Convoy: the objective is a place to be (plant, pickup, the truck, each stop's control), from ConvoyBot's plan. Raw runs: `feedback/synthetic/qa/runs-2026-11-21/` (one JSON line a run; README.txt there).

## Verdict

- **Standing still is punished hard (3 to 17x the armour a minute of moving) but not by the camping rules:** turning the camping state off changes the camper's loss by -3% to +31% (mean +10%). Moving players avoid most of it; the Riot Captain cannot touch a kiter at all.
- **Op 2 is not finishable solo by any bot:** Convoy 0/12 (every ace and camper run dies on the act-2 leg, stop 3 to 4), Sabotage 0/12 (ace blows 2 of 3 sites), Uplink 0/12. The Juggernaut is lethal to every bot (it is not "easy" headless; kr0's hand check decides).

## Open items

- **(a) Back-off before a sprint or hurl: refuted.** A lone walker never opens the gap before its first sprint or ram (0.0 m from 15, 25, 35 and 50 m); the Juggernaut 0.1 to 0.2 m. What reads as a back-off is the ram's shove: the mech flies 4.3 to 14.9 m in 0.5 s (WalkerShove 9.4 m), then the walker tells again (`backoff.txt`).
- **(b) Rooftop camper barely touched: refuted on this roof.** Roof camper 82 to 517 armour/min, 3.4 to 13.5x the ace; 55 to 87% is drone orbs, walkers lurk and do ~0, and the Captain rams or spears it off the roof in 17 of 24 runs (`roof-fall.txt`). The 2-flank-drone fallback is not needed here; check a taller roof by hand.
- **(c) Camping penalty +19% vs the 2x bar: confirmed for the rule, wrong frame for the game.** Camper vs ace in the same wave: 4.1x, 7.5x, 10.3x, 3.2x. Camping rule on vs off: x0.97, x1.31, x1.13, x0.98 (roof x1.07, 1.24, 1.00, 0.85). The plan's 2x bar is met by standing still itself, not by GDD-D145 to D147's camping clauses.

## Numbers

Wave probe (`waves-*.jsonl`): jump to wave 2 or 3, armour 1e5 so every style plays 90 s, starter kit, seeds 4 to 9 (6 each). Armour lost a minute (mean; camp = share of time flagged camping).

| Wave | Camper | Roof | Kiter | Ace | Camper/ace | Camper, camping off | Ace, camping off |
| --- | --- | --- | --- | --- | --- | --- | --- |
| L1 w2 | 57 (camp 0.44) | 111 (0.91) | 13 (0.06) | 14 (0.30) | 4.1x | 59 | 10 |
| L1 w3 | 79 (0.44) | 82 (0.89) | 14 (0.23) | 11 (0.28) | 7.5x | 60 | 15 |
| L3 w2 | 393 (0.56) | 517 (0.94) | 27 (0.09) | 38 (0.23) | 10.3x | 348 | 51 |
| L3 w3 | 228 (0.52) | 238 (0.88) | 13 (0.13) | 70 (0.26) | 3.2x | 233 | 60 |

Sources (share of armour lost): camper L1 w2 drone orbs 56%, walker rams 21%, Captain spear 11%; L3 w2 orbs 57%, rams 21%, sniper 15%; roof 55 to 87% orbs. Ace L1 w3 Captain spear 62%. Every source has a tell (telegraphed share 0.93 to 1.0); the ace's own dodgeable share 0.71 to 1.0. With a level-3 garage the camper's median drops 362 to 175/min, still ~5x the ace.

Whole raids and op 2 (real armour; seeds 4 to 9 for the Undercity Uplink, 4 to 7 for op 2 at alert 2):

| Raid | Style | Success | Mean time (s) | Armour/min | Ended at | Top sources |
| --- | --- | --- | --- | --- | --- | --- |
| Uplink L1 | camper / kiter / ace | 0/6, 0/6, 0/6 | 130 / 102 / 435 | 103 / 97 / 20 | waves 1-5 / 1 / 4 | ace: Captain ram 42%, orbs 30% |
| Uplink L3 | camper / kiter / ace | 0/6 each | 34 / 90 / 346 | 202 / 94 / 38 | waves 1-2 / 1 / 2-4 | camper: orbs 60%, sniper 40% |
| Op 2 Convoy | camper / kiter / ace | 0/4 each | 371 / 128 / 403 | 28 / 91 / 28 | stops 3 / 1 / 3 done | walker rams 44-48%, orbs 26-44% |
| Op 2 Sabotage | camper / kiter / ace | 0/4 each | 155 / 47 / 120 | 43 / 130 / 56 | sites 1 / 0 / 2 blown | orbs 73-78% (kiter: rams 93%) |
| Op 2 Uplink | camper / kiter / ace | 0/4 each | 39 / 207 / 181 | 200 / 35 / 65 | waves 1-2 / 1 / 2-4 | rams 31-48%, orbs 35-51% |

Riot Captain alone, 40 m off down the open street (`captain-L*.jsonl`, 6 seeds, 150 s cap): camper dead in 22 to 24 s every seed (Captain left at 25% L1, 45% L3); kiter **0 armour lost, 12 of 12**, no ram tell at all, at most one spear; ace kills it in 12 to 32 s, losing 0 to 66 (mean 19 L1, 25 L3; rams 71 to 80%).

Juggernaut from the activation (`jugg-L*.jsonl`, 6 seeds, real armour): camper dead in 16 to 17 s (boss at 66 to 85%; charge 37 to 62%, leap 25 to 29%, **no hurl**); kiter dead in 43 to 123 s (L1), 49 to 92 s (L3), boss untouched; ace kills it 3/6 at L1 (40 to 66 s), 1/6 at L3. Hurl tells a minute: kiter 4.5 / 3.3, ace 2.1 / 1.8, camper 0. A still, non-firing mech (armour 1e5): 0 to 2 hurls in 31 s after the landing, 411 to 542 armour lost.

## Top 10 findings (combat and difficulty first)

1. **High: the Convoy's act-2 leg is a death spiral solo.** 7 of 8 ace and camper runs clear stops 1 to 3 (ace seed 4 by 156 s), then die between the rail crossing and the fork; 0 of 10 resumes (seeds 4 and 5) clear it, and the eighth run spends its 3 resumes at stop 2. The barricade (700 hp, 16+ s of starter fire) is shot from up to 49 m off the truck, so the truck holds (`why 0`, no pilot within 12 m) while act-2 drops, a Bulwark and snipers land; then each wipe resumes with 30 armour of 100 (`Revive.Armor`) and the truck keeps its damage (`min(now, checkpoint)`). Feel: progress lost at the same spot, each retry weaker (no agency). Evidence: `convoy-ace-4-trace.txt` (t200-250: "rolling False why 0 ... dTruck 42-49", truck 1080 to 22). Fix (`Sim/RaidConvoy.cs` `convoyResume`, `MissionTune`): resume at full armour and the checkpoint's truck armour; solo BarricadeHp x0.5 (350). Repro: `repro/2026-11-21-QA-3.json`.
2. **High: the camping rules barely add to standing still (+10% mean).** The punishment kr0 asked for comes from base mob fire (orbs 56-71% of a camper's loss). If kr0 wants the rule itself to bite, it needs a camping-only effect: e.g. a squad's wind-up cooldown x0.6 at a camping mech (new `HlTune.CampFireMul` 0.6, `Sim/RaidSquad.cs`) and `SprintCd` x0.5 while its mech camps. Evidence: `waves-*-nocamp.jsonl` vs `waves-*.jsonl`. Breaks: challenge escalation (the tell "you are camping" changes little).
3. **High: the Riot Captain has no answer to a moving pilot.** Kiter 0 armour in 150 s on 12 of 12, no ram tell; the spear (15 to 30 m) and sprint never land. A camper-killer only. Feel: the elite looks like a threat but is ignorable; low challenge for a mover. Fix (`Sim/HlElite.cs`, `HlTune`): `SpearMax` 30 to 45, `SprintCdElite` 4.5 to 3, Elite `SprintHi` 60. Repro: `repro/2026-11-21-QA-4.json`.
4. **Medium: Sabotage forces a 4 s camp at a guarded support.** Kiter dies planting at site 1 on every seed (47 s, 4 rams, rams 93%); the ace blows 2 of 3 then dies, orbs 73 to 78%. Feel: holding E is a dead zone with no defence. Fix (`MissionTune.PlantHold` 4 to 3, or cancel a plant only on a hit, not a dash). Evidence: `op2-strike.jsonl`.
5. **Medium: op 2's Uplink is a wall at alert 2.** Camper dead in 24 to 71 s in waves 1 to 2 (200/min, 3.1x the ace); ace dead in waves 2 to 4; the Undercity L1 ace loses 20/min, the Foundry ace 65. Fix: hand-check first; candidate `OpFlow.FoundryUplinkSnipers` 3 to 2. Evidence: `op2-uplink.jsonl`.
6. **Medium: the Juggernaut is lethal to every bot, not easy.** The camper dies to the charge and leap before any hurl; the hurl fires 2 to 4.5 a minute at movers and did 0 to 32 a run. kr0's "too easy" needs a hand check; the bots never read the leap ring (QaMover dodge share 0.17 to 0.8). No knob until then; if it is easy by hand, `HurlEvery` 7 to 5. Evidence: `jugg-L1.jsonl`, `jugg-L3.jsonl`.
7. **Medium: the walker is a menace to a still mech.** A lone walker rams a still mech 7 times in 25 s (154 armour, a starter mech dies in ~16 s) and the shove re-opens the gap every time; in whole L1 raids walker rams are 51% of the kiter's loss. "Not a menace" is not reproduced headless (`backoff.txt`).
8. **Low (bug): after its shove, a walker sprint-tells at a camping mech 14.7 m away.** The camping clause (`dist > WalkerEngage` 13.75) starts a 0.7 s paw and a 1 m run before the ram tell: camping makes a lone walker weaker (7 rams vs 8, 154 vs 176 armour). Fix (`Sim/RaidWalker.cs` `walkerStart`): `dist > WalkerEngage + 3`. Repro: `repro/2026-11-21-QA-2.json`.
9. **Low (good): kiting alone does not win.** The kiter loses only 5 to 27 armour a minute in a 90 s wave, but a wave it never shoots never ends: in whole raids it dies in wave 1 after 46 to 161 s (L1), drone orbs and walker rams about half each (`uplink-L1.jsonl`). Moving avoids most damage; it does not replace killing.
10. **Low (tooling): MechHit's B is coarse** (0 is every projectile; the Captain's riot gun and the boss ricochet are both `Orb.Red`). Add the attacker id to MechHit (an unused field) so QA and the damage HUD can name the source.

UI/UX (from numbers, not the screen):

- **UX-1 Medium: a moving pilot is told it is camping.** The ace is flagged camping 20 to 37% of a raid (34 to 64 Camping-on events in one L1 raid: the red ring and the "marked" tone every 7 to 13 s), the kiter 6 to 44%; strafing round a fight stays inside the 14 m box. It costs little armour (ace camping-off: 10 to 60/min vs 11 to 70) but the feedback lies about what the player did (agency, feedback honesty). Fix: `HlTune.CampBox` 14 to 8, or require under 20 m of path over the window (`Sim/RaidSquad.cs`). Repro: `repro/2026-11-21-QA-1.json`.
- **UX-2 Medium: the Convoy never says why the truck holds while you shoot the barricade** (truck `why 0` for 20 to 40 s in every failed run); check the truck banner by hand.

## Best and worst moment (headless)

- Best: the ace against the Riot Captain alone: dead in 12 to 32 s for 0 to 66 armour, ram tells read and dashed (`captain-L1.jsonl`).
- Worst: the Convoy resume: back at stop 3 with 30 armour and a 507-armour truck, dead again 43 s later (`convoy-ace-4-trace.txt`, t274 to t317).

## What to tune (suggestions, not applied)

| Knob (file) | Now | Suggest | Why |
| --- | --- | --- | --- |
| Convoy wipe resume armour (`RaidConvoy.convoyResume`) | `Revive.Armor` (30%) | full | finding 1 |
| Truck armour on resume (same) | `min(now, Cp.Armor)` | `Cp.Armor` | finding 1 |
| `MissionTune.BarricadeHp` solo | 700 | 350 | 16+ s off the truck solo |
| `HlElite.SpearMax` / `HlTune.SprintCdElite` | 30 / 4.5 | 45 / 3 | finding 3 |
| `HlTune.CampBox` | 14 m | 8 m | UX-1 |
| new `HlTune.CampFireMul` | none | 0.6 | finding 2, only if kr0 wants the 2x from the rule |
| walker camping sprint gate (`RaidWalker.walkerStart`) | `> WalkerEngage` | `> WalkerEngage + 3` | finding 8 |
| `MissionTune.PlantHold` | 4 s | 3 s | finding 4 |

**Go/no-go for an itch push: no-go for op 2** (Convoy and Sabotage cannot be finished solo by any pilot here; blockers: findings 1 and 4, then a hand check of 5 and 6). Op 1 (Undercity) and the smarter mobs: go, pending kr0's hand check of the Juggernaut and walker feel.

Not run: the hands-on pass and screenshots (no Unity), co-op, seeds 8 and 9 for op 2 (time), the Foundry district on other district seeds (the game plays HlTune.Seed's).
