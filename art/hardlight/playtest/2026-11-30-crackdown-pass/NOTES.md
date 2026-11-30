# Crackdown pass, 2026-11-30

Editor play on kr0-linux (worktree off origin/main `48c432af0`), scene `HardlightRaid.unity`, Game view 1920x1080, audio muted, sandboxed save. `op 1` (the Undercity Uplink raid, seed 678947959, contract Bring it down, condition Scrap storm, twist Deeper insertion), then `liberation 7`. The hands were the QA ace pilot (`QaLive.Pilot("ace")`, 60 s at a time) and, for the Liberation, `tp` to the zone plus `killall`; `god on` for the tier steps. Not the F9 autopilot.

## Captures

| File | What |
| --- | --- |
| `01-tier0-natural-1min.png` | 1:07 natural, wave 2 cleared: plate top right, scrap (17) under it, tier 0, bar a third full (95 of 300) |
| `02-natural-wave4.png` | natural run, wave 4 |
| `03-natural-3min.png` | 3:07 natural, 294 points |
| `04-natural-tier1-rising.png` | tier 1 reached naturally at 3:15 (309 points): one pip lit. The Rising card had already come and gone between poll and capture (it was said: `Picker.Said(CrackdownRising)`) |
| `05-tier3-high.png` | dev `crackdown 1800`: three pips, Dz33 "Crackdown is climbing. Heavies are coming." |
| `06-tier5-max.png` | dev `crackdown 3300`: five pips, dark red plate, Dao's Max line. **Bug: the COMBO x2 block and STILL · DRAINS x2 draw over the Crackdown plate and the scrap count** |
| `07-tier7.png` | dev `crackdown 4800`: seven pips, dark red plate, patrols of Bulwarks with an Elite |
| `08-liberation-wave4-ended-x2.png` | Liberation, wave 4 ended at 2:21: the meter counts double from here (`CrackdownLate`) |
| `09-liberated.png` | LIBERATED · +30 SCRAP, ring pink, patrols stop. **Wrong text: the top line says UPLINK READY / EXTRACT ▸ ENTER in a Liberation, which has no Uplink** |
| `10-liberation-report.png` | the report after the Liberation extract (dev mission: banks nothing, so no +N Crackdown line) |
| `11-tier5-combo-after-fix.png` | after the fix: tier 5 with COMBO x4 and STILL · DRAINS x2 up, the combo block now sits under the scrap plate, clear of the meter |

## What I saw

- **Natural pace:** 0 to 300 points took 3:15 with steady kills (noise about doubles the 1/s clock). Tier 1 by time alone would be 5:00.
- **Patrols per tier:** tier 3 (Uplink raid, after wave 4): two walkers every 24 s, at most 4 alive, they close on the mech from 30 to 40 m. Tier 5: an Elite and a Bulwark landed (the hunter cap of 6 held the rest back). Tier 7: four Bulwarks and two Elites in turn; the slow Bulwarks fell 100 to 160 m behind a running mech and lifted off at the 160 m leash, as designed. No patrol stuck in place.
- **Liberation:** before wave 5 at most 2 patrol units alive (PreClimax), full table after wave 4 ended (up to 5 alive). LIBERATED stops the patrols. At the extract `CrackdownResets` is true (the op's meter goes to 0; covered by `HardlightLiberationTests.TheExtract_AfterLiberated_ResetsTheOpsCrackdown`). In play it cannot be seen yet: op 1 is still Uplink-first until slice S3 lands, and a dev Liberation banks nothing.
- **Comms:** CrackdownRising (tier 1, said), CrackdownHigh (tier 3, Dz33, shown), CrackdownMax (tier 5, Dao "Whole city is on you. Leave now.", shown). The card sits left-middle and does not cover the meter.
- **Fast affix at tier 7:** there is no Fast affix in the GDD, the backlog or the code; nothing to check.
- **Shoved out of the zone:** with `god on`, standing still with `fire nearest`, the mech drifted 160 m out of the Liberation zone over about 100 s of wave 5 (walker hits?). Not chased down; worth a look if a real pilot sees it.

## Console

1 error, the known SailOut lab renderer (`SailOut-Renderer is missing RendererFeatures`); no game errors.
