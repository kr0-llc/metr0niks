# Metr0niks open questions

Oct 20, 2026 · updated Oct 28, 2026 · @kr0

## Decided so far

Most questions are now answered. The GDD reflects every decision below as of 2026-10-25 (they come from the [GDD review](../feedback/synthetic/gdd-review-2026-10-25/SYNTHESIS.md) and the [prototype reconciliation](../feedback/synthetic/gdd-review-2026-10-25/prototype-reconciliation.md)). The TDD was updated the same day; its architecture choices are Proposed in the [TDD decision history](../decisions/tdd-decisions.md).

| Date | Decision |
| --- | --- |
| 2026-10-20 | The game is named Metr0niks |
| 2026-10-20 | ~~Timing ring: press a heavy weapon's or ability's button to start the ring, release at the right time~~ Changed: only heavy weapons use the ring; shoulder actives have none (GDD Combat) |
| 2026-10-20 | Drop pods: a marker and countdown show where one will land; at least one per wave, at a random time |
| 2026-10-20 | ~~Light weapons: minigun, plasma cutter and shotgun~~ Changed: the rail rifle is a fourth light weapon (GDD parts list) |
| 2026-10-20 | ~~Reactors come in tiers and set speed and thrust time in the air~~ Changed: reactors set power, speed, weight and heat; there is no thrust time (GDD parts list) |
| 2026-10-20 | ~~Rarity tiers: white, green, blue, purple, orange. Higher tiers have better stats and cost more scrap~~ Superseded: three tiers, common, rare and epic (GDD-D16) |
| 2026-10-20 | Scrap is the only currency |
| 2026-10-20 | PC only, keyboard and mouse only for now |
| 2026-10-20 | Building damage is permanent for the whole match |
| 2026-10-20 | The camera doesn't react to damage; low health shows warning colors and darkness creeping in from the screen edges |
| 2026-10-20 | ~~Damage disables regions (left weapon, right weapon, legs). A disabled weapon's weight is removed, and speed follows weight~~ Superseded: deferred (GDD-D12) |
| 2026-10-20 | The mech is destroyed when its health runs out |
| 2026-10-20 | ~~Enemies break supports on purpose~~ Superseded: dropped (GDD-D19) |
| 2026-10-20 | ~~Scrap buys parts, stat upgrades, higher-tier weapons and repairs~~ Changed: scrap buys parts, weapon upgrade levels and repairs; no stat upgrades (GDD-D23) |
| 2026-10-20 | Starter mechs have basic loadouts; a player with 0 scrap can always deploy |
| 2026-10-20 | Bosses on waves 3 and 5; leaving an excursion early counts as a loss |
| 2026-10-20 | ~~After an excursion, part of the damage becomes durability damage that lowers max health and heat tolerance until repaired in the garage~~ Changed: wear cuts a part's helpful stat changes until repaired (GDD-D18) |
| 2026-10-20 | ~~Mechs progress only in excursions and are tied to the player's account~~ Changed: saved in the browser as a campaign code (GDD-D21) |
| 2026-10-20 | ~~All play is online: single-player Excursion and Gauntlet first, multiplayer after~~ Superseded: GDD-D17 and GDD-D21 |
| 2026-10-20 | Art is made by AI agents and approved by the owner |
| 2026-10-20 | Deferred: engine choice, voxel scale, minimum PC spec, time budget |
| 2026-10-20 | Each match is an excursion that ends after 5 waves |
| 2026-10-20 | ~~New Gauntlet mode: losing costs nothing, with no scrap lost and no damage to repair~~ Superseded: no Gauntlet (GDD-D17) |
| 2026-10-20 | The pitch page is the pitch only: no production plan |
| 2026-10-20 | ~~Enemy mechs can grab drop pods too~~ Changed: patrol bots and heavy loaders grab pods (GDD) |
| 2026-10-20 | If your mech dies, you lose all the scrap from that match |
| 2026-10-20 | Garage between matches only; drop pods give temporary boosts or heals, then disappear |
| 2026-10-20 | Hybrid combat: real-time movement and light weapons, ATB timing hits for heavy weapons |
| 2026-10-20 | ~~Single-player against AI first, on one map; PvP later~~ Changed: single-player and co-op, Excursion only (GDD-D4, GDD-D17) |
| 2026-10-25 | Co-op (two player mechs) ships in the first version; "no multiplayer" leaves the non-goals (GDD review, issue 1) |
| 2026-10-25 | ~~The first version stays always-online; the GDD must state why and define disconnects (GDD review, issue 4)~~ Superseded: server features are in the backlog (GDD-D21) |
| 2026-10-25 | ~~Zones are an account unlock: extracting opens the next zone for good, never lost on death (GDD review, D3)~~ Superseded the same day: see the level-reset decision below |
| 2026-10-25 | ~~Gauntlet is practice: its scrap never banks; rewards are mastery goals and test-driving unowned parts (GDD review, D1)~~ Superseded the same day: Excursion is the only mode |
| 2026-10-25 | No cash-out after the wave-3 boss; scrap stays all-or-nothing until extract (GDD review, D2) |
| 2026-10-25 | Durability stays in the first version; the rules are GDD-D18 (GDD review, D5) |
| 2026-10-25 | ~~Metr0niks is a PvP mech game shipping a co-op PvE stage first~~ The PvP wording was dropped with the other modes (GDD-D17) |
| 2026-10-25 | ~~Disconnect mid-excursion: the player can rejoin within a window and the mech holds until they do (GDD review, issue 2)~~ Superseded: rejoin is in the backlog (GDD-D21) |
| 2026-10-25 | ~~Every mech can ram for melee damage, so losing both arm weapons never leaves it helpless (GDD review, adversarial-qa F3)~~ Deferred with damage regions (backlog) |
| 2026-10-25 | ~~A disabled weapon's weight still comes off, but the speed gain is capped below a healthy build's and the HUD explains it (GDD review, D4)~~ Deferred with damage regions (backlog) |
| 2026-10-25 | Durability floor: starter parts repair free; other parts take durability damage, and repair cost rises with the part's tier (GDD review, D5) |
| 2026-10-25 | Damage regions are deferred: the first version keeps one armor pool, as prototyped. The ram fallback and the capped weight gain wait with them (prototype reconciliation) |
| 2026-10-25 | Bosses: the same sniper on waves 3 and 5; wave 5 is a harder variant on the wrecked skyline (GDD review, D6) |
| 2026-10-25 | Excursion is the game's main mode, played single-player or co-op; it is not called "story mode", since other modes may come later. Dying in an Excursion resets the campaign to level 1 (parts and scrap stay), so zones reopen as you climb again; this is what the prototype does (prototype reconciliation) |
| 2026-10-25 | ~~Gauntlet also resets to level 1~~ Superseded: no Gauntlet |
| 2026-10-25 | ~~Co-op Excursion plays at the lower of the two players' levels~~ Changed: the room plays the host's campaign (GDD-D31) |
| 2026-10-25 | Excursion is the only game mode. Gauntlet, Draft Duel and Scrap Rush are removed from the GDD, TDD and prototype (GDD-D17) |
| 2026-10-25 | ~~The GDD has no TBDs: values come from the prototype, and what the prototype lacks is dropped or given a number (GDD-D18 to GDD-D20)~~ Superseded: audience, player fantasy and what makes it fun are TBD on kr0's instruction (GDD-D27) |
| 2026-10-25 | Server features go to the backlog: rejoin, accounts and server-held saves, online single-player (GDD-D21) |
| 2026-10-25 | No touch controls: PC with keyboard and mouse only (GDD-D22) |
| 2026-10-26 | Accepted: wear and repair numbers and armor refill (GDD-D18), wave-5 boss, drop-in lock and co-op level (GDD-D20), weapon upgrade values (GDD-D23) |
| 2026-10-26 | Extracting level 50 wins the campaign with a victory screen; a co-op partner is revived at the end of a wave for a scrap price paid by the survivor, and takes wear (GDD-D24) |
| 2026-10-26 | The campaign seed can be set (GDD-D25) |
| 2026-10-26 | Five new pillars and a synthwave audio section (GDD-D26) |
| 2026-10-26 | Audience and player fantasy stay TBD; production milestones and pricing are not in the GDD (GDD-D27) |
| 2026-10-26 | GDD corrected against the prototype and its gaps filled (GDD-D28) |
| 2026-10-26 | Scrap buys parts, weapon upgrades (Mk I to Mk III, nine weapons including the shoulder actives) and repairs; no raw stat upgrades (GDD-D23). Upgrade values are starting values for a sweep |
| 2026-10-26 | Gauntlet and touch controls confirmed gone (GDD-D29); removed from the voxel prototype on 2026-10-27 |
| 2026-10-27 | The host owns the co-op campaign: the room plays the host's level and seed; the guest keeps their own level and banks their own scrap and wear (GDD-D31) |
| 2026-10-27 | Oct 26 critique fixes applied to the GDD, TDD and companion files (corrections only, no new rules) |
| 2026-10-27 | The voxel prototype (prototype 1) and the ink prototype (prototype 2) stay separate while kr0 compares directions (GDD-D32) |

## Open after Hardlight became the game (2026-11-15)

From the game designer's review of the merged GDD (`feedback/synthetic/2026-11-15-gdd-hardlight-merge-review.md`). The GDD states what the build does today; these are kr0's calls.

- **Down at extract:** the build gives a pilot whose mech is down at extract a death (raid scrap lost, climb reset), while the spectate banner says "your scrap still banks". Which is right?
- **No revive in wave 5:** with the rule above, a wipe of one pilot on level 5 costs the whole climb. Allow one revive at the boss kill?
- **Bunker-buster heat:** the build adds no heat per buster shot (the old GDD's part costs heat +10 as a stat only). Bug or intended?
- **Pacing targets:** target raid length, climb length and scrap per raid, so the economy (about 2,100 scrap for every part) can be checked.
- **Standing-still combo drain** hits hardest while the team holds the zone in the boss fight. Keep?
- **Onboarding:** the timing ring, combo, Netsight and the zone are taught only by nudges. Run a first-time-player test?
- **Co-op levels:** the room plays the host's level (capped at what both reached) while each pilot keeps their own climb. Keep?
- GDD-D108 to D111 (the Juggernaut as the uplink boss, the 45 m zone, its speed and drone throw) are in the GDD because the game plays them; they still wait for kr0's marks.

## Design questions

Values that need sweeps (the wear share, the repair rates and the weapon upgrade values of GDD-D23) are in the [tuning history](../tuning-runs/README.md).

kr0 signed off the remaining Proposed rules on Oct 28 (revive, victory button, seed limit, repair order, kill credit, damage order, zone pairing, boss roster, report layout). Ideas not adopted and open calls are in [proposals](proposals.md).

- [ ] Target audience, player fantasy and what makes it fun: TBD in the GDD on kr0's instruction (GDD-D27). The mech-game research of Oct 26 may feed the last one.
- [ ] Where production milestones live, since they are not part of the GDD (GDD-D27). The producer's documents and the phases in ways of working section 5 are the candidates.
- [ ] The death screen offers the campaign code from before the run, and pasting it as a co-op host restores that level, which gets around the reset on death. Keep it as a deliberate retry, or remove it? (Prototype changes section 9 currently suggests adding a single-player paste box.)
- [x] Co-op campaign (GDD-D31): if the host leaves mid-match, the room ends for both (kr0, Oct 28, GDD-D52).
- [ ] Fun pass of Oct 28 ([record](../decisions/2026-10-28-fun-pass.md)): kr0 settled the rules in four rounds on Oct 28 (D35 to D43, D45, D47 to D55; D44 rejected). Every number is a starting value for the sweep; all rules signed off. Build order: [implementation plan](../decisions/2026-10-28-fun-pass-implementation-plan.md).
- [ ] Wave density on the 1.5× map (PR #12, 216 × 48 m): options and status in [proposals](proposals.md), section 3.
- [x] Fun pass economy: kr0 chose call-in supplies and trimmed income on Oct 28 (GDD-D54), then removed rerolls and trimmed income further (GDD-D55); prices go to the sweep.
- [ ] "What makes it fun" stays TBD (GDD-D27); kr0 said on Oct 28 to leave it for now. The draft line is in [proposals](proposals.md).
- [x] Boss variety (kr0, Oct 28): a boss roster drawn per level and the Warden, a big boss with snipers on its back, in the Terminus Yard (GDD-D51; values Proposed).
- [ ] Art styles in Settings during the voxel focus (GDD-D46): see [proposals](proposals.md), section 3.
- [ ] Swappable rendering (GDD-D46, accepted; deferred by kr0 on Oct 28: keep the voxel build as it is and build the separate renderer later): how the renderer is kept apart from the sim so a new look can replace voxels, and whether collision should use simple shapes under the art while destruction keeps the sim's voxel cells. For the technical-director in the TDD.
- [ ] ~~Blueprints (GDD-D42)~~ removed by GDD-D88; records and match stats (GDD-D50) need the save to keep the highest level ever extracted and lifetime records, and GDD-D49 makes the seed change every climb. The campaign code format changes; the TDD's save section needs the technical-director's update once kr0 accepts D42.

## Backlog: dropped from the GDD, to bring back only by decision

These were in the Oct 20 GDD or later drafts and have no counterpart in the prototype (GDD-D17, GDD-D19):

- Draft Duel (1v1, best of 5) and Scrap Rush (1v1 or 2v2 plus AI), and PvP in general.
- Gauntlet as a practice mode.
- Damage regions: disabling the left arm, right arm or legs, with the ram fallback and the capped weight gain that came with them (GDD-D11, GDD-D12).
- Accessibility options of any kind (kr0, 2026-11-06: "do not support accessibility right now. remove all requirements for it"): wider Perfect window, auto-release rings, remappable keys, colour-blind modes, reduced effects.
- The overheat steam damage zone.
- The Smelting Yards and Neon Financial Plaza maps; armored transports, vaults and power relays.
- The Coolant flood and Bolt-on plate pods.
- Free torso pitch for aiming at upper floors.
- Enemies that break supports on purpose.
- Server features: rejoining a match within a window with the mech held (and the match paused in single-player), accounts and server-held saves, an online requirement for single-player, and server validation of results (GDD-D21). They need the room server in the private `kr0/blackletter-chronos` repo.
- Touch controls (GDD-D22).

## Technical questions

The engine and voxel scale are deferred.

- [ ] Godot 4 or Unity? Deferred.
- [ ] Voxel size and chunk size to match the concept art? Deferred.

## Scope and production questions

- [ ] How AI-made voxel art moves from concept to the game. Deferred.

## Open for the GDD (2026-11-03)

Moved out of the GDD text when it became Hardlight only (GDD-D74).

| Question | Owner |
| --- | --- |
| Player fantasy and what makes it fun are not written (the draft fun line is in proposals); the audience is in the GDD Overview since GDD-D80 | kr0 |
| Level design: the five bands and the district checks (GDD, The district) should match `level-design.md` and `city-planning.md`, which still describe the voxel map and the megacity | architect |
| Netsight upgrades are a mix (kr0, 2026-11-06): cost down 15% a level plus an effect step at Mk III; the Mk III values are proposed (GDD-D81) | kr0 |
| Boss resistance to Blackout is 30% of the duration (3 s); tune in the sweep | architect |
| Story: the city (Metr0niks, the whole world), The State and The Krew are named (LORE-D6); still open: who leads the State, and whether the climb ever stops resetting (kr0, 2026-11-06: later; Hardlight is an action arcade game and follows its rules; a future single-player story may progress through zones or the whole city) | kr0 |
| The hand has three slots (the third locked at the start) and Trace (called Ping until GDD-D100, 2026-11-10) is always on R; the HUD and tutorial must show the locked slot | architect |
| Is Trace (formerly Ping) upgradable like the other abilities? The GDD says each ability is, so the plan assumes yes | kr0 |
| Bandwidth totals need a re-sweep with Mk III costs (Blackout 28, Trace 14) and the x1.5 gains of GDD-D99 (2026-11-10: about 200 to 280 a raid): the exploit-hunter finds income can beat upkeep at a x4 combo, so Trace's +25% never lapses and Blackout is up 57% to 85% in co-op (feedback/synthetic/exploit-hunter/2026-11-05-netsight-upgrades-plan.md) | architect, verifier |
| Bandwidth totals need a re-sweep once the Uplink antenna and Mk III costs exist: the plan computes 6 to 13 Blackout casts a raid with them, against the older "2 to 4" intent (kr0 chose to build the antenna as written and sweep after, GDD-D85) | architect, verifier |
| The GDD's wave list and boss levels differ from what Hardlight builds (the code's table is 3 drones; 3 and 1 walker; 3 and 1 Elite or boss; 4 and 1 walker; 4, 1 walker and 1 Elite or boss, bosses from level 3 on wave 3 and level 5 on wave 5, snipers and tick drones as a separate roster; GDD-D71). kr0 said Hardlight as built is fine; the GDD wave text should be rewritten to match in a GDD audit pass | architect |
