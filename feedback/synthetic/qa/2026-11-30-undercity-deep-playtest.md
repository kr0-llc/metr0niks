# Undercity deep playtest: First Light, the ? stop, the Uplink raid (playtester, 2026-11-30)

**Build:** main `1b4684f44` (S6 tutorial, protocol 113), my own worktree `~/Developer/Metr0niks-deepplay`. Solo in its Editor at 1280x720 (scene `HardlightRaid`, sandbox save via `HL_SAVE_DIR`, audio muted), played turn by turn over `unity command eval` with `Tests/QA/QaLive` (scripted moves, aim, fire, E, jet, dash, Tab; no autopilot, no god mode). Co-op on a dev Linux build of the same commit (`build.sh --only linux --dev`). Editor closed at the end. Captures: `art/hardlight/playtest/2026-11-30-undercity-deep/` (89 frames, cited by number). JSON: `2026-11-30-playtester.json`.

**Verdict.** The First Light Liberation is **too easy** (a rookie who stands in the ring and holds fire loses 8 armour in waves 1 to 4). The op 1 Uplink raid is **too hard** for the same player (3 of 3 runs died). The cause is patrol drones that hover 20 to 31 m up, off the top of the frame. Moving players avoid nearly everything they can see. What hurts is what they cannot see: an off-screen sniper and high drones. **Itch: NO-GO** (blockers at the end).

## Numbers (alert 1, seed of a fresh campaign)

| Run | Result | Time | Armour lost by source | Notes |
| --- | --- | --- | --- | --- |
| Tutorial beats | done | 22 s | training 8 | MOVE 5 s, JET+DASH 2 s, SHOOT 2.5 s, HEAVY 6 s (1 Miss, then "Heavy not charged", then a Perfect), HOLD E 3.5 s |
| Liberation (rookie: stay in the ring, fire at the nearest) | LIBERATED, banked 92 | 5:40 | sniper 60 (3 hits from 51 m, off screen), other 11 | 35 kills. Heavies: 2 Perfect of 3 presses. 1 Blackout cast (40 BW). BW sat at 100 for the last 80 s. 2 repair pods |
| Uplink 1 (mech idle at the drop, my harness let the clock run) | dead | 0:21 | drone orb 77 | wave 1 and 2 patrol drones kill a still mech in about 20 s |
| Uplink 2 (moving, fights every group) | dead, 1/3 relays | 2:59 | drone orb about 147, ticks 30 | wave 1 cleared in 15 s with 0 damage while strafing. All damage came on the road and during holds |
| Uplink 3 (moving, routes round walls) | dead, 1/3 relays | 6:08 | almost all drone orb | 150 s stuck fighting patrol drones between relays 0 and 1: kill one, another arrives |
| Uplink 4 (dev: `relays tp`, one `armor 100`, `tp` to the terminal) | dead to the Juggernaut | 1:20 | boss charge 38, boss recover 48, orb 7 | splices called groups until 17 units were alive at once. Hack took 2 s. Died 28 s after the boss landed |

Dead time in the Liberation: after each early wave's kills, about 12 s with the fill capped, then the 8 s breather. After wave 5's last tick, 22 s with 0 enemies alive and CLEAR THE WAVE on the strip. The 20 s camera hunt comes after the climax.

## Findings (most important first)

**Blockers (can't progress, as a new player feels it)**
1. **High: the op 1 Uplink raid is a wall** (61, 62, 71, 72, 73). Crackdown patrols run from the drop ("constant Crackdown"). Their riot drones sit at y 26 to 31 m: at the top edge, behind the strip or out of frame. Killing them brings more, so fighting them is a treadmill nobody explains. Feel: no **tell** and no **agency**. You are chipped from nowhere while walking. Fix: at alert 1, no patrol before splice 1 and at most 1 patrol drone until splice 2 (`RaidCrackdown`). Clamp the cruise height of patrol drones to about 12 m over the mech's floor (`HlTune`), so they stay in frame.
2. **High: no low-armour warning.** At 16 and at 2 armour there is no vignette, pulse, sound cue or Krew bark; the bar just goes white (72, 73). It breaks the **perception-action cycle**: the player can't tell they are about to die. Fix: a red edge pulse and heartbeat under 30%, plus a Spooky J bark (`HlHud`, juicer).
3. **Medium (co-op, environment): the co-op pass could not be played.** See the Co-op section below.

**Fun and onboarding**
4. **High: the off-screen sniper has no tell.** Wave 5's sniper hit a still mech 3 times for 20 from 51 m. There was no laser line in frame, no edge arrow and no marker (44). Fix: draw the lock as an edge arrow plus a red line clamped to the screen edge during the wind-up. Mark it like "the last few" (`HlHud` marker layer).
5. **High: a difficulty cliff from the Liberation to the Uplink.** Waves land 60 to 100 m out and die there. Nothing touched the ring before wave 3's Elite (25, 30). Fix: a 40 to 70 m drop ring, and the drones contest from wave 2 (`RaidLiberation` spawn ring).
6. **Medium: the cameras are not taught.** The strip reads HOLD THE BLOCK through all five waves, and only three red dots hint at the cameras. BREAK THE CAMERAS appears after the climax as a 20 s scavenger hunt (47, 48). Fix: "HOLD THE BLOCK · 3 CAMERAS" from wave 1, and a Dz33 line at zone entry (`ObjectiveStrip`).
7. **Medium: idle gaps in the hold.** The fill cap leaves about 12 s plus the 8 s breather per wave, and 22 s of nothing at wave 5 (27, 43). Fix: segment 30 s to 20 s, or call the next wave when the kills are met.
8. **Medium: the opening text is stale.** Dz33 says "we're going on an Uplink raid" (03). The city map's WHAT IT GIVES says "the garage and the city map", which the pilot already has (11). The route card lights "2 ?" orange at steps 1 and 3 (11, 56). Fix: `Opening` lines and the `CityMapScreen` route chip.
9. **Medium: the HEAVY prompt comes before its target lands.** HOLD RMB shows while the walker is still dropping onto the mech. The first press is a Miss, then "Heavy not charged" (18, 19). Fix: start the HEAVY beat on the walker's landing tick (`RaidTutorial`).
10. **Medium: Netsight is never taught.** "Netsight is live. Spend it, pilot." plays during HOLD E (21a), and Bandwidth sat full for 80 s. Fix: a TAB chip pulse plus a one-line nudge the first time BW reaches 40.
11. **Medium: the ? stop drew the Defector, which is a non-event.** Crackdown is already 0 after the Liberation reset, there is no repair, and armour reads 80/100 (52). Fix: keep the Defector off op 1's stop draw (`Stops`).
12. **Low: the report.** "Contract: Wrecking crew FAILED" names a contract I never saw in the raid. The +30 bounty has no line. The subtitle reads KREW GARAGE, and "2 PODS LOST" shows at LIBERATED (50, 51).

**UI read (judged against art/bible.md, 1280x720)**
13. **High: the top strip fights the world.** The State hologram's red and white glare sits behind it, and threats at 40 to 60 m ahead sit under it. CLEAR THE WAVE is unreadable in 45. Enemies hide behind it in 67 and 82, and SPLICE THE RELAYS is grey on grey (58). Fix: put the strip on the cream paper plate the comms cards use (`ObjectiveStrip`).
14. **High: centre toasts stack.** The verifier's frame is confirmed: PERFECT, SPLICE THE BOX, ADDED TO BESTIARY, COMBO X2 and speed lines all in one frame (20-heavy3-hit). Also VAULTS SEAL AT ACTIVATION over HOLD E · SPLICE RELAY and RELAY 0 M (74), and LOCKED · RELAYS 0 OF 3 under VAULTS SEAL (85). Fix: one toast lane with a queue. Hold the bestiary card while a prompt is up. The vault line goes to Netsight only.
15. **Medium: markers overlap the HUD.** CAMERA markers sit under the Crackdown panel (22, 25, 47). REPAIR and CAMERA labels stack (45). VAULT 165 M sits on the mech in a Liberation that opens one vault (30, 33). Fix: clamp markers out of the HUD rects, and no vault markers in a Liberation.
16. **Medium: big things right in front of the camera.** Pods, drones, drop smoke, debris and the cyan zone disc fill a third of the frame when they are near the lens (16, 30, 33, 40). In the boss fight the camera sat inside the Juggernaut: a dark blur and WEAK POINT! with no mech visible (84). Fix: fade anything within about 8 m of the lens, and handle camera collision with the boss.
17. **Low: unexplained marks.** A row of dotted red rings along the bottom edge (79 to 84). "2▾ ▼1" over Bandwidth. "STILL · DRAINS X2". COMBO X2 lingers 10 s.
18. **Good:** Netsight reads at a glance: powers, Bandwidth, keys, cameras, one-click cast (38, 39). Krew comms cards, refusal text ("Heavy not charged"), and the zone ring turning red when contested (35).

**Look (art/CANON.md, art/bible.md)**
19. **High: drone orbs read crew pink.** I sampled `#fd83aa` (71, 73), against the canon rule that government shots are red. The earlier `OrbHdr` fix does not hold at night near the lens. Fix: emission at most 1.0 and no bloom on orbs, or an ink outline in `#e0283c` (`ActorViews`).
20. **Medium: the State hologram blows out.** It reads as a white-pink blob with spark cubes, not a projected figure (47, 49). The one change: cap the core emission below the bloom threshold so only the rim blooms and the scanlines show (`HlHolo`).
21. **Medium: the market ads read as dull posters.** The picture is a dim grey crop, and the scrolling words are cut to "T MKT NIGH" (27, 43). The one change: raise the picture's emission and contrast and add the ink frame line (`Hardlight/Screen`).
22. **Medium: the podium and the mech.** The podium is a flat grey plane with no ink or paper (88, 89). At night the Breaker is dark on dark asphalt and the reticle covers it (13, 14). Fix: a crew-pink rim on the mech at night, and decals and fixtures on the podium.

## Best and worst moment
- **Best:** LIBERATED: the ring flips pink, Dz33 says "That's all of them. State can't see you." (50). Runner-up: the first Perfect on the training walker (20-heavy3-hit).
- **Worst:** Uplink 3. At 16, then 2 armour, with no warning, I traded fire with drones I could not see, then stuck on a deck pillar and died (72, 73).

## What to tune (knobs only, not applied)
- `RaidCrackdown` alert 1 Uplink: patrols from splice 1, not from the drop, with a cap of 1 drone until splice 2. The deaths came on the road, not in the fights.
- `HlTune` riot drone cruise height: at most 12 m over the mech's floor (seen at y 26 to 31). It keeps the **tell** in frame.
- Sniper at alert 1: 20 to 12 damage, and a wind-up of at least 1.5 s with an edge arrow. 60 armour from an invisible source is unfair.
- `LibTune` segment: 30 s to 20 s, and wave drop ring 60 to 100 m to 40 to 70 m. Less idle time, and the ring gets contested.
- Juggernaut at alert 1: charge 28 to 20 and recover-hit damage x0.6. It killed a full mech in 28 s.

## Co-op
Not played: two blocks, so the anomaly hunter's results (`2026-11-30-anomaly.md`, QA-1 guest drops at start, QA-6 rejoin drop, no desync) stand alone.
- **LAN port collision:** the host always opens 7777 and there is no `-hlport`. Another agent's co-op batch was running on the same PC. My guest joined their room twice (their runs `u6` at 05:42 and `v1` at 05:46 are contaminated), so I stopped.
- **Relay route:** the online room hosted (PFFN6J). The guest joined the relay, then got "HLNET failed Timeout". Both copies ran at 1 fps under Xephyr on a loaded GPU (90).
- Lobby copy: "Everyone is ready. Press START." with the second slot empty (90). Fix: add `-hlport N` to `HlNetBoot` for parallel testers, then rerun this pass with the coop persona on a quiet machine.

## Itch push: NO-GO
Blockers: (1) the op 1 Uplink wall (1); (2) the co-op guest drop at start (anomaly QA-1); (3) no low-armour warning (2); (4) the strip and centre-stack overlaps (13, 14); (5) pink State orbs (19). Resume code at the ? stop (clean campaign, before the Uplink): `HL1-EwEBXAAAAMBXHx8BAAAAAAAAAAIAAAAAAAAAAAAAAFMAAAAAAQUACxEEAAABBAABCgABEAABAQQAAQEBAQACAAABAQEBAQABAAAAUAAAAFAAAADynjQUQP2tAgEAAAABAAAAEAAAAA8AAAAAAAAAAAAAAAAAAAAAAAAA_wMAAAAAAAAAAAAAAAAAAAAAuyB65g`.

Not checked: the Chapel and Bazaar stops, a full clean Uplink win, the charge and extract after the boss, the hologram and ad A/B switches (`look` holocanon, adpics), the web build, audio and juice sound.
