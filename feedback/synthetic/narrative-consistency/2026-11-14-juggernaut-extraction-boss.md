# Narrative consistency: Juggernaut extraction boss (plan mode, 2026-11-14)

**Verdict: concerns.** No block, no canon broken. The plan fits the Juggernaut and node lore; four stale lore numbers need a lore-writer edit, and three calls are kr0's (why night falls, amber lamps on units, the red-to-gunmetal ratio). Nothing here is made canon; every wording below is proposed.

## Answers to the five checks

1. **Boss at every event: fits.** `enemy.juggernaut` (canon) says it lands "when the crew activates the uplink node", never on it, and that "the State builds Juggernauts in its factories". The node entry says the hack "triggers the State's response: its boss". One per district, sent by the State, on activation, 18 m away: all agree. Only NC-4 (the "or an Elite" clause) goes stale.
2. **Drone throw: no contradiction (NC-5).** The riot-drone codex says it "was built to be replaced, not to be clever" and that security drops drones "sometimes on a mech". Spending one as a missile is the same contempt. "Issued and identical" (art/bible) is about look, not care. The Juggernaut has no written motive; do not invent one. Proposed wording, for kr0 to pick, in the report JSON: a codex line and two barks.
3. **Day to night: a deliberate departure (NC-7), and no fiction reason exists (NC-8).** Lines that say night: `lore/bible.md` Tone ("Cyberpunk night"), `place.the-city` ("Wet night streets"), `art/bible.md` line 7 ("at night, in the rain"). None says the city is always dark. A blackout reason fails: lamps and neon come on as the sky dims, and Blackout in lore shuts machines off. Two proposed reasons: the State trips a lockdown protocol that dims the day and lights the lamps, or the Krew's broadcast takes the Crown. Presentation-only is a third option. Rain removal (NC-9) is not a lore change: lore only says wet streets, which stay.
4. **Palette: two kr0 calls (NC-10, NC-11).** Lore already allows "dark gunmetal" under red, so more gunmetal is a ratio change; only the riot drone's literal "Red hull" and `art/bible.md`'s "light only, not a unit colour" for sodium orange conflict. "Units turn red" (bible line 16) reads well with an amber idle lamp that turns red on a hunt. Keep each unit kind identical to hold "issued and identical". No clash with crew pink and cyan or megacorp cyan and magenta.
5. **Names: none needed.** Grab, throw, lob, StateFleet and ASSET-062 are internal. A bark that names the throw or the security's name for the Juggernaut needs a lore entry first (style.md Names).
6. **Stale lore facts:** `enemy.juggernaut` line 18 ("450 health ... 1.8 m/s"; NC-1), `place.extraction-point` line 29 ("about 30 m"; NC-3) and line 26 ("or an Elite"; NC-4).

## Findings by severity

| Id | Severity | What | Smallest fix |
| --- | --- | --- | --- |
| NC-1 | medium | Lore 450 HP, 1.8 m/s vs D110 (900 base, 5.46 m/s) | Proposed lore line without numbers, pointing at the GDD |
| NC-7 | medium | Day start vs "Cyberpunk night" | Flag to kr0; day is the opening beat, night the raid's end state |
| NC-8 | medium | No reason night falls; a blackout reading fails | kr0 picks: none, State lockdown, or Krew broadcast (all proposed) |
| NC-10 | medium | Drone "Red hull" vs slate-lean drone, 50/50 walker | Per-kind ratio, hull stays red; kr0 marks variant B art first |
| NC-11 | medium | Amber unit lamp vs "light only, not a unit colour" | Move the art-bible rule, or keep red lamps |
| NC-2 | low | BOARD D102 "not an Uplink Crown" vs canon "is an Uplink Crown" | Current is the Crown (kr0 2026-11-13); annotate BOARD line 7 |
| NC-3 | low | Zone "about 30 m" vs D109 45 m | Drop the number from lore after D109 is accepted |
| NC-4 | low | "boss, or an Elite" vs always the Juggernaut | One-clause lore edit |
| NC-5 | low | Drone throw: no contradiction | Optional codex line and barks (proposed) |
| NC-6 | low | Thrown drone "explodes"; riot-drone lore has no explosion | One proposed line: the hull and its cell |
| NC-9 | low | No rain vs art bible "in the rain" | No lore edit; art-director may update art/bible |

## Node note (D102 vs 2026-11-13)

Current is the 2026-11-13 line. `place.extraction-point` (canon, updated 2026-11-13) says "The uplink node is an Uplink Crown"; `place.uplink-crowns` agrees. BOARD line 7 (D102 note, "not an Uplink Crown") is older. No lore edit; do not cite it.

## Not checked

See `not_checked` in the JSON: Blackout vs boss resist, Warden vs Juggernaut at level 5 (a GDD rule), level 1 and 2 ease, sniper lore for "slate-dominant as canon", the tick, Bulwark and Elite skins.
