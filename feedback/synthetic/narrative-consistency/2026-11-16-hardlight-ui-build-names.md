# Narrative consistency: Hardlight UI build names (plan mode, 2026-11-16)

**Verdict: concerns.** No motive or ludonarrative break. One canon conflict needs kr0 (NC-1). The rest are naming drift and proposed lore that the plan leans on. JSON: `2026-11-16-hardlight-ui-build-names.json`.

`npm run lore:check`: 0 errors, 22 warnings. All warnings are canon entries leaning on proposed ones, and they matter here: `place.extraction-point` and `enemy.juggernaut` lean on proposed `faction.government`.

## Findings

| Id | Sev | Kind | Conflict | Routes to |
| --- | --- | --- | --- | --- |
| NC-1 | high | lore_vs_lore | Canon `place.extraction-point:21` says "The name players see is \"uplink node\"". The plan's S2 scan (BOARD 365) bans "UPLINK NODE" and uses "Uplink" as the one name | kr0 |
| NC-2 | medium | name_collision | kr0's 2026-11-13 "Upl1nk" spelling for comms (GDD 477, hardlight.md 58) becomes "Uplink". GDD-D115 does not list the Audio section | kr0 |
| NC-3 | medium | name_collision | The canon banner art says WARDEN, a different proposed boss (four-legged, `enemy.warden`). The build letters JUGGERNAUT, which agrees with canon lore. A global WARDEN string ban would block the backlog boss | kr0 |
| NC-4 | medium | uncited_fact | The splash district names (Underpass ... Terminus Yard) come only from proposed `place.overpass-sector-4`, which was written for the retired one-map voxel layout (GDD-D56). The GDD now draws each district from the seed, Undercity to podium. "Underpass" sits close to "Undercity" | kr0 |
| NC-5 | low | timeline | The level-5 splash shows Terminus Yard. Proposed lore makes it the Warden's arena, but the Juggernaut is the level-5 boss | kr0 |
| NC-6 | medium | name_collision | "Netsight powers" (plan, canon Dz33 "installs powers") against the GDD's rule word "abilities" (234, 281, 490, 505, 536) and "hand". D115 (4) swaps only "hand". It is open whether Trace counts as a power | architect |
| NC-7 | low | lore_vs_lore | Proposed `term.bandwidth` says the meter is shared by the crew. The GDD (221) and the plan's per-pilot vitals panel make it each pilot's own | kr0 |
| NC-8 | low | name_collision | D115 lists only Interface and Glossary. The old words also appear in the premise, core loop, climb, garage, co-op and audio (GDD 9, 28, 33, 42, 70, 128, 317, 319, 422, 438, 477) | architect |

## Options (never picked here)

- **NC-1:** (a) kr0 amends the canon fact to "Uplink" (proposed). (b) The build uses UPLINK NODE as its one name. (c) "Uplink" on short beats and "uplink node" in longer text, recorded by kr0 as one name in two lengths.
- **NC-2:** (a) "Uplink" everywhere, and the GDD and spec follow. (b) "Upl1nk" stays as Dz33's glitched radio form of the same word, comms only, exempt from the scan (proposed).
- **NC-3:** (a) kr0 marks a relabelled v2 banner. (b) v1 stays the canon look and the lettering comes from lore. (c) In either case, limit the WARDEN ban to the uplink beats.
- **NC-4:** (a) The five names become canon district kinds, one per level (proposed). (b) Generated district names get a naming rule and a lore entry (proposed). (c) Ship them as proposed and ask kr0 on the Review Desk.
- **NC-5:** (a) Retire the Warden-arena facts until the Warden leaves the backlog. (b) Keep them as foreshadowing (proposed).
- **NC-6:** (a) Use "powers" everywhere and widen D115 (proposed). (b) "Powers" on screen, "abilities" as the rule word. (c) "Powers" names the hand only, and Trace stays "Trace (R)".
- **NC-7:** (a) The lore-writer proposes Bandwidth as each pilot's meter. (b) The shared meter goes to proposals as a co-op variant.
- **NC-8:** (a) Widen D115's section list. (b) Log a follow-up row.

## Clean (checked, no conflict)

- NEW CLIMB matches the GDD Title ("New climb"). No lore term exists for climb, and none is needed.
- "save code" has no lore or canon text against it. Only the GDD's "resume code" needs the change (NC-8).
- HOLD E · HACK IT, DROP THE JUGGERNAUT / THEN HOLD THE ZONE and UPLINK READY agree with canon `place.extraction-point` (activate to hack, boss falls, hold the area) and `enemy.juggernaut`.
- `content/text/` has no canon line using any of the changed words.
- The title's Metr0niks uses a pink zero, as `lore/style.md` asks.

## Not checked

- The quit warning's claim that the climb is lost was not checked against save persistence (a rules question).
- "NEXT: district" on the report is named in the Specialists line but is not in S1's report item.
- "WAVE n/4" against the GDD's five waves is a rule question for D115.
- Line-by-line style lengths of the plan's tip and confirm strings were not measured.
