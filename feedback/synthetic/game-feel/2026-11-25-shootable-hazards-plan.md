# Shootable hazards in every mission: game-feel plan audit (2026-11-25-shootable-hazards-plan)

**Verdict: concerns** (plan mode, on paper; Convoy sweep and playtests as evidence). Brief: `briefs/2026-11-25-shootable-hazards-plan.yaml`.

kr0's ask ("hazards players can activate or shoot to help them defeat enemies") is the right one, and the sim rules hold up: one shot, a 1.2 s tell, the tripper owns the kills, D164 stands. On paper it still leans on luck, for four reasons. Uplink waves land away from the mechs and spread out. Pours and lives cannot touch the drones that make up waves and relay guards. Stray fire trips a trigger early. Netsight never shows a hazard, so the Decoy or Blackout combo that would make this agency is not planned. No 0 on readable, responsive or fair, so not a block.

Rubric (whole plan): readable 1, responsive 2, satisfying 1, on-theme 2, fair 1.

## High

- **GF-1 The wrong kind on drone targets.** Relay guards are "2 riot drones on posts" until alert 3 (`gdd.md:81`). First Light is alert 1 and the Foundry Uplink is alert 2. U3 (live) and H10 (pour) serve relays and cannot hurt drones. Waves 1 to 4 are 2 to 3 drones, at most 1 walker, plus ticks. Fix: relays and drone-heavy waves get a burst or a drop. Pours and lives go to Sabotage posts and wave 4's Bulwark group. Add a lint that the kind can hurt the roster it serves.
- **GF-2 Pours at 25/s are the Convoy's measured dud.** "H5 ... kills 1 in 4 fires: the pour (25 a second, 8 s) does not kill a 192 hp walker" (`qa/2026-11-23-convoy-r2-sweep.md:181`). `HazPourEnemyMul = 1f` is off and Convoy only. kr0: either widen D195 (12) (50/s on State enemies) to every crew pour inside D206, or stop reusing H5 as an Uplink pour.
- **GF-3 Bunching is luck unless the plan builds the lure.** Waves land "60 to 100 m from the mechs ... on open ground away from the mechs" with spacing (`gdd.md:62,65`), and drones hold about 40 m off. "Serves wave N" spots are guesses. The agency kr0 wants is Decoy on a footprint (8 s draw, more than the 1.2 s tell), Blackout on a crowd standing in one, a Supply pod as bait, or kiting walkers across a drop. Put these combos in the plan and in the fun criteria.
- **GF-4 Netsight shows no hazards.** The map lists enemies, mechs, pods, vaults and relays (`gdd.md:269`). On the street, the amber diamond shows within 140 m and the footprint within 60 m (`ConvoyHazardTells.cs:30`), which is good. Add armed hazards as amber icons with footprints on the map, grey once spent, and have the Decoy and Blackout preview flag when it overlaps a footprint. Views only. This is the "city is a weapon" pillar.
- **GF-5 Stray fire spends hazards.** `hz.Hit += dmg` builds up for the whole raid from any shot segment, heavy, buster or mortar that crosses the box (`RaidConvoyHazards.cs:134,157`). In an Uplink the fight sweeps past triggers, so chip damage sets one off with nobody in it. Fix: Hit decays (40 within about 1.5 s). Test: 39, a 2 s pause, then 39 more does not trip.

## Medium

- **GF-6 The sight lint repeats H5.** H5 passed on paper, yet "cannot be shot from where a pilot stands ... no tell shows" (`qa/...stagger-playtest.md:38`). Lint it as a gun-height shot that reaches the box first, from 2 or more route points 20 to 60 m out. Then run a capture pass on each new trigger before B ships. The raised triggers (H10, H11, U5) also need the camera pitch checked.
- **GF-7 Only drops say what they did.** `CRUSHED xN` exists for drops only. Add a tag for burst, pour and live in the tripper's colour, and a hold on a burst with 2 or more kills. Bug: a pour credits the enemy's last hitter (`RaidHazards.cs:219`), not the tripper. That breaks D206 (2) in co-op, so pin it in a test.
- **GF-8 Keep pilot damage.** It makes the area a place you lure enemies into, it is on theme, and option (d) would turn it into a free nuke. But in co-op the trip can come from behind. Add a local HUD chip and sting while my mech is inside a tripped area. 1.2 s at 8 m/s is 9.6 m, so a mech at a burst's centre gets out only with a dash. Test that.
- **GF-9 Once per raid is right.** The Uplink moves forward, so a re-arm (option c) is rarely seen and invites camping. The stinginess comes from GF-5 and from a duo sharing 6. Lint at least one hazard per wave band and per relay that can hurt what is there.
- **GF-10 First Light should teach it.** Fire the radio line when an armed hazard first has 2 or more enemies inside, not when it is merely in reach. Put U1's disc where wave 1 actually fights: a burst's 150 at the edge does not kill a 160 hp walker at alert 1.

## Low

- **GF-11 Sabotage is the best home.** Guards on posts really do bunch. Trading the quiet bonus for a loud opener is good agency if it shows on screen. Site 2's only hazard is a pour, so give it a burst or a drop.
- **GF-12 Gate on hands, not bots.** The Convoy numbers are upper bounds ("never aim", `sweep.md:92`). Add a playtester pass that aims at the triggers for real, and "stray trips at most 1 a run".

## On the asked questions

- **Noticed before the fight?** On the street, yes within 140 m once the lint is a real shot test (GF-6). Not on Netsight (GF-4).
- **1.2 s tell + one shot satisfying?** The tell length is right: readable, under the strobe line, short enough to land on a crowd that is standing still. It satisfies only if the kind kills what is there (GF-1, GF-2) and the payoff is counted (GF-7).
- **Where enemies bunch?** Sabotage posts: yes. Relay posts: yes, but they are drones, so use burst or drop. Waves: only if the pilot brings them (GF-3).
- **Once per raid?** Keep it (GF-9).
- **Hurt pilots?** Yes, with a personal warning (GF-8).
- **Agency over luck?** Not yet: GF-3, GF-4 and GF-5 are the agency fixes.

## Not checked

Exact coordinates (city-planner), Sabotage rosters per site, whether a burst's Collapse hit breaks a Bulwark shield (a nice combo if so), exploit angles (exploit-hunter). RAG queries to run: `lore:ask "Undercity street props transformer gas bottles fuel bowser hanging sign"`, `art:find "Undercity hazard props transformer tank neon sign"`.

Hand-off: architect folds GF-1 to GF-12 into the plan. GF-2 goes to kr0 (widen D195 (12)). Game-feel runs again in build mode after slice B, with captures and a hand-played pass.
