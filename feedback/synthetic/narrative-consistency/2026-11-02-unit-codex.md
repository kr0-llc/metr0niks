# Narrative consistency: unit codex (2026-11-02-unit-codex)

**Verdict: concerns.** Nothing here is canon, so nothing blocks. Fix NC-1 to NC-3 before kr0 marks the artboard.

Mode: audit. Scope: `content/text/_proposed/2026-11-02-unit-codex.yaml`, `lore/_proposed/enemy.riot-drone.md`, `lore/_proposed/enemy.police-walker.md`, checked against `lore/`, `design/gdd.md`, `art/bible.md` and `art/style/hardlight-ink.md`. `npm run lore:check`: 0 errors, 1 warning (Warden is the name of both frame.warden and enemy.warden).

The two new enemy entries are clean: they match the GDD and the art, and they already list their own open questions. Hardlight is a separate game (BOARD.md:29), so findings against GDD rules only matter where Hardlight keeps those rules. The drafts cite them.

## High

- **NC-1 Two Wardens on one artboard** (name_collision). Codex 4 is Support, but it is filed under `frame.warden` (`name: Warden`, yaml:31,33). Codex 11 is the Warden boss (`enemy.warden`). Options: (1) rename frame.warden's name to Support and keep Warden as an alias; (2) add a new proposed `frame.support` and retire `frame.warden`; (3) keep the frame's name and rename the boss.

## Medium

- **NC-2 10 m in the bible, 8 m in the codex** (lore_vs_lore). `lore/bible.md:7` still says "10 m war mechs". The codex and both art bibles say 8 m (kr0, "for now"). Options: update the bible, or keep metres out of lore text.
- **NC-3 Government colour** (lore_vs_lore). `faction.government:17` says "clinical white, blue and sodium orange". Every government unit in the codex is red, which is art canon. LORE-D1 is still proposed, and it does not list `lore/bible.md:16`. Options: accept LORE-D1 and fix bible:16, or reject it and recolour the codex.
- **NC-4 Two scales** (lore_vs_lore). In the codex the Warden is 28 m (yaml:95). The GDD Warden is "a 6×6 m body 5 m up" (gdd.md:429), and the voxel map is 8 m high (level-design.md:9). `enemy.warden` and the riot drone's "drops from 9 m" use GDD metres. Options: label GDD sizes as voxel-build values, keep only ratios in the codex, or split Hardlight facts from voxel facts.
- **NC-5 Runner "leaves first"** (ludonarrative). yaml:23 says "It reaches the node first and leaves first." gdd.md:54 says "Leaving early ... counts as a death." Options: reword it as breaking off fights, or propose a per-mech early extract.
- **NC-6 Support "rarely gets the kill"** (ludonarrative). yaml:32 says it. The rules pay for kills: kill credit drives combo scrap, contracts and stats (gdd.md:85,174), and nothing rewards shielding or the drone. Options: propose assist or block credit, or reword the codex.

## Low

- **NC-7 Tim-o backstory** (uncited_fact). "The frame every other crew frame was drawn against" (yaml:5) settles something `frame.tim-o:18` leaves open, and grounds Tim-o in `faction.crew` with no relation in its entry. Its pink tags come from draft ASSET-012, not canon art. Options: add it as a proposed fact, or cut the sentence.
- **NC-8 Runner canine redesign** (uncited_fact). yaml:22 credits "kr0's canine redesign". No record of it exists in feedback/human/, BOARD.md or frame.runner. Options: transcribe kr0's word, or hold the text until the new sheet exists.
- **NC-9 Weapons the rules never fire** (ludonarrative). The codex gives the Bulwark a "short gun" (yaml:86) and the Warden "two rotary cannons" (yaml:95). It also gives the Bulwark an open rear core, but the rules have no bonus for hits from behind. The GDD Bulwark only bashes (gdd.md:416). Options: add them as Open questions like the police-walker turret, propose Hardlight rules for them, or cut the lines.

## Not checked

The riot drone's red bursts and the police walker's turret (both already Open questions in their entries). Netsight's orange heat signatures. GDD player 1 orange next to Longshot's burnt orange. `art/style/unit-lore.md` repeating each context line instead of showing the codex text. Exact word counts. Enforcer rules.

Options are listed, never chosen; kr0 decides. Full record: `2026-11-02-unit-codex.json`.
