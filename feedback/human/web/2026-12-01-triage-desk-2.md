# Player feedback triage, 2026-12-01 (desk)

8 new reports: one likely co-op progression blocker on desktop, a SailOut shader bug, a batch of desktop UX/tooling asks, and a difficulty-balance ask kr0 needs to weigh in on.

Routing: the coordinator passes each group to its thread (feedback/human/web/2026-12-01-triage-desk-2-groups.json). Run by the Project Desk; kr0 can ask for a re-run.

## Blocker
- **26453d84** (desktop, Hardlight-style district/ops flow) — district map didn't sync after the player died, hiding the team's completed mission and blocking progress to the next node: "i died but my partner finished liberation op1 mission1. the district map didn't update. so when i get back to the district view. i don't see liberation as completed. but our team completed it. i should be able to continue to 'unknown stop'"

## Bugs
| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| Ads go black in toon shader | 3ce1b4ad | "this ad and many others seem to go black when i switch to toon shader view." | SailOut, LinuxEditor, Undercity rebuild scene |

## UX
| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| Dao's city-map-to-garage intro sequence | c486cf57 | "we should leave dao's message for the first time the user opens the map. at this point in onboarding we should still be seeing an animation. after dz33 says yo... get in a mech, we zoom in to the city map sphere it's a simplified view without the back to garage button and without dao's webcam nor bank number, etc. see the garage be selected pulse yellow then we zoom into the garage and transition to the garage scene. then later when user clicks 'to metr0niks' for the first time, dao introduces h" | Hardlight, WebGLPlayer; message cuts off mid-word, onboarding idea |
| Limited dev console for public release | 0bf967f1 | "give a devconsole for public release version. just with limited commands like for clearing map, going to specific op or mission (achieving victory in each along the way)." | desktop build |
| Host info / join code in esc menu | 25f8d50f | "if i'm hosting. when i go to the esc menu. i should have host info including join code." | desktop build |
| Lighting feels vertically cramped; lag and prop placement | e7a48c8d | "the area feels a little vertically cramped with all the lights. the lights are cool keep them but. maybe higher up. simplify the area for lag's sake. put ads in more logical places. put hazard barrels around." | desktop build |
| Small F2 feedback hint | 93f5bd1f | "show f2 in small font somewhere for 'enter feedback'" | desktop build |

## Rule asks (kr0 decides; flagged, not decided)
- 879b0221 (desktop): "all missions that start with first light. should be easier. liberation should have shorter waves. mobs less health too." — difficulty/balance change, kr0's call.

## Duplicates
None.
