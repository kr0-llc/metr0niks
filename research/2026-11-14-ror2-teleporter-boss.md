# Risk of Rain 2: teleporter event and boss, and what we can borrow

Date: 2026-11-14. Research note for kr0. All facts paraphrased from public wiki pages; checked via page reads on 2026-11-14.
Confidence marks: [ok] stated on the page, [soft] stated loosely or sources disagree, [none] not found.

## Sources
- T = https://riskofrain2.wiki.gg/wiki/Teleporter
- D = https://riskofrain2.wiki.gg/wiki/Director
- M = https://riskofrain2.wiki.gg/wiki/Shrine_of_the_Mountain
- S = https://riskofrain2.wiki.gg/wiki/Shrines
- FC = https://rogueranker.com/focused-convergence-ror2/ (item guide)
- EA = https://riskofrain2.fandom.com/wiki/Early_Access_Artifacts_Content_Update
- SND = https://riskofrain2.wiki.gg/wiki/Soundtrack
The fandom Teleporter page returned HTTP 402, so only wiki.gg was read in full for the teleporter. Only the first ~100k characters of T, S, D and M were read.

## 1. Start and end of the event
- One teleporter per stage. A player interacts with it to start the event [T, ok]. Nothing is charged before that.
- The objective reads "charge the teleporter" with a percent counter [T, ok].
- The boss director wakes 3 s after activation [D, ok]. The wiki says only "a short delay" on T. Ordinary stage spawning stops 3 s after activation [D, ok].
- At 99% charge, natural spawning on the stage stops, even if the boss still lives [T, ok].
- The event ends only when BOTH hold: charge is 100% and the boss is dead [T, ok]. Then the dome vanishes, locked interactables open, and orbs turn into portals [T, ok].
- Any player who uses the teleporter again sends the whole party to the next stage [T, ok]. Nobody has to be inside.
- Special variant: a trial teleporter charges instantly once its boss dies [T, ok]. This is the closest cousin to our "boss first, then charge" order.

## 2. The charging zone
- Radius: T describes a red dome about 120 m across, i.e. about 60 m radius, and says the glow particles' radius was raised from 38 to 60 [T, soft: the page is loose on the exact number; I could not confirm it from a second source]. The Void Fields holdout cells are 20 m radius [S/Void Fields, ok], a smaller variant.
- Boundary: a translucent red dome, with slow orange particles that help players find the teleporter, and a rim glow added later [T, ok].
- Charge speed: all living players inside gives full speed; a share inside gives that share (2 of 4 is half); nobody inside gives no progress [T, ok]. Fastest charge is about 90 s [T, FC, ok]. The wiki does not say whether progress ever drains; I found no mention of it.
- Dead players seem to be ignored (the fastest time is stated for "living" players) [T, soft].
- Does the zone grow or move? No. It is fixed at the teleporter. Only the Focused Convergence item changes it: it shrinks the zone and speeds the charge, up to 3 stacks. Numbers disagree: T and EA say +30% speed and -50% radius per stack; FC says the radius halves with each stack; the stacking wording is unclear [soft]. If the holder dies the zone goes back to normal [FC, ok].
- Side effect that matters: interactables that appear outside the dome after charging starts stay locked until the event ends, apart from barrels and scrappers [T, S, ok]. The shrine of the mountain cannot be used once charging has begun [M, ok].
- Placement: the teleporter tends to be put far from the start point, may share a spot with other interactables if there is room, and some placements are awkward (water, partly in terrain) [T, ok]. The dome is big enough that placement quirks rarely matter.

## 3. The teleporter boss
- Spawns when the event starts (3 s director delay), near the teleporter, not at the end [D, T, ok]. Exact spawn distance: not found [none].
- Chosen by a dedicated boss director. Budget: 600 credits scaled by the square root of the difficulty coefficient [D, ok]; a base of 800 shows in M's example [soft: different base]. It picks from the champion list first and may exceed the normal enemy cap [D, ok]. If no champion is affordable it spawns a mass of ordinary monsters (the "horde") [T, D, ok].
- Count and elite tier scale with budget: the same budget can buy several weak bosses, or one stronger one, or one Elite. Tier-1 elites cost about 6x a base enemy, tier-2 about 36x; tier 2 appears from about stage 6 [D, ok]. Boss health grows with living players [D, ok].
- Bosses and elites show a red health bar [T, ok].
- Reward: one random Uncommon-tier item per player, dead players included; each has a 15% chance to become the boss's own signature item [T, ok].
- Music: the boss tracks play during the teleporter event, stage tracks play while exploring [SND, ok]. Sky or fog change at the event: I found no source for one [none]. Do not assume it exists.

## 4. Extra pressure and the mountain shrine
- During the event, a separate teleporter director spawns one monster every 0.5 s in bursts, rests 2 to 4 s between bursts, has a credit multiplier of 2.0 and caps at 6 spawns per burst [D, ok]. The normal slow and fast directors are switched off, so pressure comes from one source.
- Continuous credits grow with difficulty and player count: multiplier x (1 + 0.4 x coefficient) x (players + 1) / 2 [D, ok]. Monster budgets track difficulty, not player count; interactable budgets rise 50% per extra player [D, ok].
- Mountain shrine: free to use, optional, set before the event. Each use doubles the boss budget [M, ok] (T says only that the boss pay rises). Items per teleporter = players x (1 + shrines) [M, ok]; T words it as +100% each [T]. This is the same point, stated differently; read them as consistent.
- Why it works (my reading, not a sourced claim): one clear bar and one visible boundary make a simple goal. Fighting while you must stay inside gives positioning tension. The partial-share rule makes a lone escape cost the whole team. The 99% cut-off removes endless spawning near the end, so a final push feels fair. The shrine makes risk a player choice before the event.

## 5. Transferable ideas (summary)
Visible boundary plus progress bar; share-based charge speed; pause (not drain) when empty; a single dedicated director for the event; budget-based boss choice with scaling; opt-in risk for more reward; spawning cut at the end; boss music at the event; locking side activities during the hold.

## Our rules, for the mapping (design/gdd.md, Extraction and Bosses)
- Mech about 8 m; zone ring 30 m radius (GDD-D103), grows 0 to 30 m over 6 s on activation; inside means within the radius and reachable by floor or air.
- Wave 5 drops on activation, boss by the terminal (18 m from the node, inside the zone); charge starts only when the boss dies; 60 s at full share, share-based, pauses empty and never drains; charge trickle of one drone per 8 s, max 4 alive, walkers from 30 s.
- Wave 5 boss is the harder variant (1.5x health, 30% faster attacks); the Warden is level 5's boss.

## What to borrow
1. Zone size vs the 8 m mech. RoR2's dome is about 60 m radius, big against a body of a couple of metres. Ours is 30 m, nearly 4 mech lengths in radius, so a mech covers a small slice. Keep 30 m but test 40 m for co-op with kiting bosses. GDD: only the zone-radius number (GDD-D103). Risk: low; a number tweak, retunable.
2. Charge starts at the boss's death in our rules; RoR2's charges from the start and needs both charge and boss death. Offer this as a proposal only: let the charge begin at activation (zone full by 6 s) and end only when charged AND the boss is dead. GDD: rewrite the Charge bullet. Risk: high; it changes the pacing of the whole raid. Playtest before accepting.
3. Cut the trickle near the end. RoR2 stops stage spawns at 99%. Stop the charge trickle at 90%, so the last stretch is a visible finish. GDD: one clause in Charge. Risk: low.
4. Single pressure source. RoR2 shuts the other directors off and runs one. Our trickle and the wave-5 remainder are already separate; state that the approach trickle ends at activation (it does) and cap total live enemies in the zone. GDD: wording only. Risk: low.
5. Boss budget scaling. RoR2 picks a boss or several smaller ones from a budget. Let the wave-5 slot below level 5 use the budget (one Elite at level 1-2, a boss from level 3) and add a second Elite per two levels. GDD: Bosses table plus Levels (the boss and Elite counts currently never change). Risk: medium; this breaks the "counts do not change" rule in Levels.
6. Opt-in risk (mountain shrine idea). A free uplink-side "overclock" toggle before activation: each use doubles the boss budget and the raid's scrap. Needs kr0's rule decision and a decision row. GDD: a new Extraction bullet. Risk: medium; check with exploit-hunter for scrap farming.
7. Reward to the whole team. RoR2 pays every player, dead ones included. Our salvage crate goes to the first mech that touches it. Pay the crate to every living pilot's save, or keep it and add a bonus per pilot. GDD: Salvage crate. Risk: medium; changes co-op value.
8. Lock side activity during the hold. RoR2 locks interactables outside the dome. We could stop scrap cube pickup outside the zone while charging, so players stay home. GDD: Extraction, Charge. Risk: medium; may feel punishing next to our "scrap stays physical" rule.
9. Gradual presentation shift when the boss arrives: dusk to night lighting over the 6 s zone growth, boss music cue on activation, a boss health bar at the top. RoR2 has no confirmed sky shift, so this is our idea, not a borrowed one. GDD: a presentation line in Extraction (view only, no rules). Risk: low; juicer-owned.
10. Show the share. Our share rule (one of two inside gives half speed) is invisible. Add a "x of y inside" counter and speed readout on the progress bar. GDD: HUD line. Risk: low.
