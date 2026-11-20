# Terminology audit (2026-11-20)

kr0 asked whether there is a glossary to align everyone on campaign, ops, mission, raid, quest, extract, Uplink, Convoy, Strike and the rest. There was one at the end of `design/gdd.md`, but it covered only in-raid terms (ATB to Zone) and missed the structure words (campaign, op, district, raid type, mission, quest, Convoy, Strike, garage, frame, Krew, Crackdown, alert). It also had stale rows: "Raid: five waves and the extraction" (Convoy and Strike have no waves) and "Charge from the Juggernaut's landing" (the Warden takes the Uplink when its switch flips).

The GDD glossary is now split in two: **From campaign to wave** (each term with its player word, internal name and retired words) and **In a raid** (the old table, sorted, fixed, plus Patrol, Netsight powers, Warden, Strike (heavy)). Where a term is contested it says **Open** and points to a Review Desk question.

## Questions (answered by kr0 on 2026-11-20, [GDD-D151](../decisions/gdd-decisions.md))

Answers: mission replaces raid (the Uplink raid is a mission type); the Strike mission is renamed Sabotage, the Breaker's heavy keeps Strike; alert everywhere; NEW CAMPAIGN; UPLINK TAKEN and KREW-HELD on screen; Krew for the faction, team for the pilots. The table below kept as asked.

| Id | Conflict | Default until kr0 answers |
| --- | --- | --- |
| `q-term-mission` | "Mission" is kr0's word in [GDD-D148](../decisions/gdd-decisions.md) ("the Uplink mission of the first district") and the code's word for a raid type (`MissionHud`, `MissionTune`), but no screen says it; the GDD says raid | Raid on screen; mission is internal |
| `q-term-strike` | "Strike" names the planned raid type ([GDD-D129](../decisions/gdd-decisions.md)) and the Breaker's planned melee heavy ([GDD-D125](../decisions/gdd-decisions.md)); the GDD also calls a raid "a strike on a State district" and the city map says "The State strikes back" | Strike stays the raid type |
| `q-term-new-climb` | Ops replaced the climb ([GDD-D123](../decisions/gdd-decisions.md), [GDD-D124](../decisions/gdd-decisions.md)), but the title still says NEW CLIMB and CONTINUE · LEVEL N | Unchanged until answered |
| `q-term-level-alert` | One difficulty number, two words: the lobby says RAID LEVEL, the op card says ALERT, the GDD uses both | Alert for ops, level for the raid |
| `q-term-uplink-node` | [LORE-D8](../decisions/lore-decisions.md) took "uplink node" off the screen, but the GDD's campaign says you "take the Uplink node", kr0 said "Uplink nodes, not Crowns" (2026-11-16), and the op note prints "op N's uplink node taken" | Uplink node is the design word; on screen the district reads KREW-HELD |
| `q-term-krew-crew` | "Krew" is the faction; "crew" (lowercase) is used for the pilots in a raid (crew marker, crew comms, crew pink) | Krew for the faction, team for the pilots in a raid |

## Code and UI strings that disagree with the glossary

**Done 2026-11-20** (quick-fix pass, this file's thread): every row below except HARDLIGHT RAID (the product name, not decided) and Revive (a rule question) is renamed in code, with the tests that check the strings; the dev console's help and errors say mission too (command names unchanged). Player-facing strings first. Also new from the answers: every player-facing "raid"/"RAID" string becomes mission/MISSION (ABANDON RAID, NEXT RAID · DAO, CO-OP RAID, HOST A RAID, the NetErrors lines), `Strike` UI text becomes Sabotage (dev `strike` command can stay), and `CONTINUE · LEVEL N` becomes `CONTINUE · ALERT N`.

| File | String | Disagrees because | Waits on |
| --- | --- | --- | --- |
| `unity/Assets/Hardlight/Runtime/Ui/TitleScreen.cs:54`, `Runtime/Ui/PlayerWords.cs:57` | `NEW CLIMB` | Ops replaced the climb; a new save starts a campaign at First Light | `q-term-new-climb` |
| `Runtime/Ui/TitleScreen.cs` (header comment) | `CONTINUE · LEVEL N` | A campaign's progress is its op and step, not a level | `q-term-new-climb` |
| `Runtime/Ui/PlayerWords.cs:51` | `CLIMB COMPLETE` | Right only for the co-op climb; fine while the climb exists | `q-term-new-climb` |
| `Runtime/Ui/CityMapScreen.cs:50` | `The State strikes back: defend nodes.` | "strikes" next to the Strike raid type; "nodes" on screen against LORE-D8 | `q-term-strike`, `q-term-uplink-node` |
| `Runtime/OpFlow.cs:293` | `op {id}'s uplink node taken` (the op note banner) | "uplink node" on screen against LORE-D8; also lowercase "op" | `q-term-uplink-node` |
| `Runtime/Ui/LobbyScreen.cs` | `RAID LEVEL {n}` | The op card says ALERT for the same number | `q-term-level-alert` |
| `Runtime/FirstRaidTip.cs:12` | `... drop the Juggernaut, hold the zone.` | Wrong boss when the Warden switch is on; should use `PlayerWords.BossName` | none (bug, quick fix) |
| `Runtime/FirstRaidTip.cs:11` | `Clear five waves, then extract.` | Dead text from before the Uplink; delete with `ExtractionZone` | none (cleanup) |
| `Runtime/Ui/NetsightScreen.cs:231` | `ELITE  (crown)` | "Crown" is a retired word for the Uplink; here it only names the icon. Low priority | none |
| `Runtime/Ui/PlayerWords.cs:76` | `NEXT RAID · DAO` | Fine for an Uplink raid; with ops the card shows the next op step | `q-term-mission` (if mission wins) |
| `Runtime/Ui/TitleScreen.cs`, `Runtime/HlHud.cs`, `Ui/LobbyScreen.cs`, `Net/NetCode.cs` | `HARDLIGHT RAID`, `Hardlight Raid | join code` | The game is Metr0niks; Hardlight is the build's name. Not a glossary question, noted only | kr0 if wanted |
| `Runtime/Ui/Comms.cs` | `Crackdown is climbing.` | Harmless verb, but "climb" is a retired loop name | none |
| `Runtime/Spectate.cs:40,50` | `NO REVIVE NOW` | kr0 said "no revive" on 2026-11-15, but the GDD still has Revive at wave clears; a rule conflict, not a word one | GDD check (gdd-keeper) |

Internal names that stay as they are (they only need the glossary's Internal column): `MissionHud`, `MissionTune`, `MissionViews/` (raid types), `Climb` and `Level` in the sim, "crew pink" in code comments, `faction.crew` in lore ids, `place.extraction-point` for the Uplink.

## GDD text outside the glossary

- `design/gdd.md` Controls and Co-op: "Ping, the crew marker" (waits on `q-term-krew-crew`).
- `design/gdd.md` World and story: "What a raid is: a strike on a State or megacorp district" (waits on `q-term-strike`).
