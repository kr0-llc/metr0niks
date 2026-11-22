# Game feel: Uplink relays plan (GDD-D167) with State vaults (GDD-D166)

**Verdict: concerns** (plan mode, on paper only). Request `2026-11-21-uplink-relays-plan`.

Relays plus vaults do what kr0 asked: the walk to the Uplink gets content, Netsight gets a reason to open, and the podium vault sits on the relay loop as a rich detour. Kept splice progress makes fighting while splicing kind. The risks are in stacking, reach and reading, not in the idea.

Rubric (plan as a whole): readable 1, responsive 2, satisfying 1, on-theme 2, fair 1.

## High

- **GF-1 Co-op split can stack every hunter on one lone pilot.** The 5-alive cap ends when the beacon lights, so after wave 4 a lone pilot can meet relay guards (3) + responses (2) + trickle aimed at that relay (2) + patrols (2 to 3) + a podium-vault squad (4): 13 to 14, with no revive. Fix: an after-wave-4 cap of 6 non-wave hunters per pilot, aim the trickle at the less-pressed pilot's goal, no relay responses while a vault squad hunts that pilot; add a co-op split test.

## Medium

- **GF-2 Loop length is unbounded.** Only a 60 m minimum spacing; opposite quarters at 130 m are 260 m apart. Estimate: 2 adjacent relays add 50 to 70 s (in the 45 to 90 s criterion), opposite about 100 s, alert 3's three relays 130 to 150 s. Fix: a generator cap (direct walk + 250 m for 2, + 330 m for 3), adjacent quarters for 2, pinned on seeds 1 to 60.
- **GF-3 "Explore early" is mostly out of reach.** Relays are 70 to 130 m from the terminal while waves 1 to 3 play bands back; the wave-2 "splice them any time" nudge points 150 to 300 m away. Fix: nudge at wave 3's clear with an 8 s nearest-relay pulse; one relay on the insertion side so wave 4's 6 s lulls are splice windows.
- **GF-4 The locked beacon pulls new pilots to a refusing terminal.** Fix: objective line SPLICE RELAYS n OF N while any is left; locked beacon drawn grey-red with one tower segment per splice; E at the locked terminal pulses the remaining relays and shows NEXT 85 m. Use N, not a hard-coded 2.
- **GF-5 Roof relay in First Light.** Jet platforming for a first-time pilot on the mission that must not stall. Fix: alert 1 places Pocket + Under only; Roof from alert 2.
- **GF-6 Three hold-E rules.** Vault and terminal restart on let-go, the relay keeps. Keep kept (Q2 yes) but make it read: a notched ring on the mast visible within 60 m, "40% KEPT" in the prompt, a latch click on release, not the fail sound.
- **GF-7 Route choice is thin.** With 2 relays and the trail to the nearest, solo order is nearly forced. Option for kr0 on Q3: from alert 3, 3 relays and any 2 needed (roof jet vs pocket fight vs under-deck); if 3-of-3 stays, GF-2's cap is required.

## Low

- **GF-8 A splice has no felt payoff.** No scrap is right; add a link-line pulse and a tower segment per splice, and UPLINK OPEN plus a Krew line at wave 4's clear when all were spliced early.
- **GF-9 Under relay by the podium vault.** Keep every relay at least 12 m from a vault door so one E never means two things.
- **GF-10 Q1: every Undercity Uplink (default yes).** First Light only would teach a dropped mechanic; seed-varied relays make each walk differ and slightly slow Sweeps.
- **GF-11 A re-seated relay moves with no world cue.** Add a RELAY MOVED toast, an instant trail re-lay and a 2 s ghost glow.

## Answers to the brief

- After-wave-4 walk: good at 2 adjacent relays; needs the loop cap (GF-2).
- Route choice: real in co-op, thin solo (GF-7).
- Splicing under fire: kept progress is right; make it read (GF-6).
- First Light load: vault at wave 1, relays at wave 3 not wave 2, no Roof at alert 1 (GF-3, GF-5).
- Co-op split, no revive: the one high risk (GF-1).
- LOCKED · RELAYS n OF N: needs an objective line and a locked beacon look (GF-4).
- Q1 yes, every Undercity Uplink; Q2 kept; Q3 3 from alert 3 only with a loop cap, or 2 of 3.

## Not checked

Played feel (build mode needs captures of a solo alert-1 and a co-op alert-3 relay walk); RaidGarrison wake radii in code; exploits (exploit-hunter); "relay" lore fit (narrative-consistency); comms density across tier, vault and relay lines. RAG queries still wanted: `lore:ask "relay mast Uplink node pirate broadcast"`, `art:find "Uplink beacon tower lights"`.
