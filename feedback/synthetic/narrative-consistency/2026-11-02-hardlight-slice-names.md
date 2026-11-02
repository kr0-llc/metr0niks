# Narrative consistency: Hardlight Raid slice names (plan mode)

**Verdict: concerns.** Nothing blocks M1, and every name in the plan is a placeholder. But M1 adds two enemy names that have no lore entry. "Blackout" now names three different things. The voxel enemy entries also carry the Hardlight enemies, though kr0 calls Hardlight a separate game. The M2 reset to level 1 contradicts the chosen concept. Nothing in lore/ is canon, so no finding breaks canon.

Brief: `briefs/2026-11-02-hardlight-slice-names.yaml`. Record: `2026-11-02-hardlight-slice-names.json`. `lore:check`: 0 errors, 1 warning (Warden, which predates this plan).

## Medium

- **NC-1 Blackout name clash (name_collision, to kr0).** It names a Netsight power (`hardlight-netsight.md:20`, term.netsight), a voxel sector condition (`gdd.md:81`) and a possible "Blackout run" mode (`01-hardlight-raid.md:89`). The power and the condition both cut enemy sight, so players will mix them up. Options:
  - rename the power
  - rename the condition
  - make them one in-world act at two scales (proposed power.blackout)
- **NC-2 Riot drone and police walker have no entry (uncited_fact, to architect).** `BOARD.md:37`. The only lore mention is a list in `enemy.enforcer.md:17`, and `style.md:9` requires an entry first. Their GDD roles (patrol bot, heavy loader) have no entries either. Options:
  - draft proposed entries before HUD text uses the names
  - show only "drone" and "walker" on screen
  - record them as aliases on new patrol-bot and loader entries
- **NC-3 Voxel entries carry Hardlight enemies (lore_vs_lore, to kr0).** kr0 calls Hardlight a different game (`gaps:5`). Yet tick drone is an alias of enemy.scuttler ("The Freight Yard's zone enemy"), and rooftop sniper is an alias of enemy.bounty-sniper ("Rides the Warden's platforms"). Options:
  - one world, with facts tagged by game
  - split ids
  - a Hardlight-only bible
- **NC-4 Death reset against the story campaign (ludonarrative, to architect).** M2 says "A death resets to level 1" (`gaps:80`). The chosen concept says "the campaign never resets" (`01-hardlight-raid.md:89`) and plans a story campaign with a named pilot (`:53`). Options:
  - follow the concept
  - keep the reset and label it a POC placeholder
  - make the reset a separate mode

## Low

- **NC-5 Is the sniper a boss or a tier? (lore_vs_lore)** enemy.bounty-sniper calls it a boss. enemy.enforcer lists rooftop snipers as a tier, separate from the district boss. Settle it before M4.
- **NC-6 "Spiking the uplinks" (uncited_fact).** Bandwidth fills from it (`gaps:66`), but uplinks belong to Way B, which the plan did not pick, and no milestone builds spikes. There is no lore entry for "uplink". Without them, the hacker meter fills only from combat.
- **NC-7 Solo Netsight (ludonarrative).** Solo slows time to 20% and co-op braces the mech, with no fiction for either. It also leaves out the crew hacker, whose lore role is the solo power (`char.crew-hacker.md:17`).
- **NC-8 Breaker (tone).** The name comes from image-model board text, which `style.md:30` bans. It is fine as a code name; keep it off the garage and HUD until kr0 adopts it.
- **NC-9 No power entries (uncited_fact).** Blackout and Structural mark have no power entries, and `lore/powers/` is empty. Draft proposed entries when M3 is planned.
- **NC-10 "Police" or "security"? (lore_vs_lore)** The plan says "police". faction.government says the forces are "security", but the bible says "riot police". Pick one word.
- **NC-11 Unnamed places (uncited_fact).** Raid Lab's bands (Undercity, civic strip, podium) and the vault tower have no place entry, and the district is unnamed. Fine while they stay internal labels.
- **NC-12 "Walker" overload (name_collision).** Police walker, riot-shield walker (Bulwark), riot-control walker (concept boss) and command walker (Warden) are four different enemies.

Every option is for kr0 or the architect to choose. Options marked `"proposed": true` in the JSON suggest new facts and are not canon.

## Not checked

- The Warden warning from lore:check (it predates this plan).
- Structural mark rules (M3).
- The pod, contract and condition names M2 copies from the GDD.
- The art boards (never evidence of canon).
- Bandwidth farming (exploit-hunter, M3).
