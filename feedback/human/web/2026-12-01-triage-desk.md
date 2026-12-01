# Player feedback triage, 2026-12-01 (desk)

20 new dev-build reports cover bullet/hazard feel and clarity, several UI/menu clarity issues, two likely bugs (elite invisibility, stuck crosshair), one localization request, and a handful of small polish and onboarding asks.

Routing: the coordinator passes each group to its thread (feedback/human/web/2026-12-01-triage-desk-groups.json). Run by the Project Desk; kr0 can ask for a re-run.

## Blocker
None.

## Bugs
| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| Elite becomes invisible mid-fight | cae739d3 | "the elite sometimes becomes invisible to me while fighting it." | Needs repro; could be a render/visibility bug. |
| Crosshair stuck to character, can't aim | 63bdc5cb | "i can't move the cross hair. its stuck to the character." | Likely input or camera binding bug. |
| Garage lighting: mech half dark | 014190d2 | "the garage looks bad. the mech is half dark." | Lighting/material issue, firebase build. |
| Loading screen shows wrong mission name | 7c982cdf | "it says the mission is first light. that's not true this mission is \"Liberate\". First Light is an optional onboarding the happens on op1 mission1. it can be skipped." | Splash/loading text mismatched to actual mission; see duplicate note below. |
| Esc exits to home screen instead of settings | d954c83d | "pressing esc should open the regular settings menu. at the moment it puts the user back to the home screen." | |
| Juggernaut respawns instantly after death | 5116769f | "el juggernaut se quedo sin vida y aparecio otro, cuando termino su barra de vida." (Spanish: the Juggernaut ran out of life and another one appeared when its health bar ended) | Possible unintended respawn/spawn-loop; needs repro. |

## UX
| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| Drone bullets travel forever at full force | 543ed50c | "drone bullets need to fade away or do less damage over time... start fast at first and then decay in speed and intensity until fading away." | Feel/tuning ask. |
| No reminder to visit vaults when hurt/long since last visit | 4cb4305d | "remind users to get vaults if they haven't ina while or are hurt. \"Find a vault with netsight. They have repair pods.\"" | Suggested VO/UI line included. |
| Hazards need more juice | bb87ab33 | "improve juice for the hazards. keep it simple but improve game feel." | |
| Hazards hard to read as hazards | 5f156e16 | "make sure hazards in this district have models and are easy to see as hazards." | |
| Hazards should be easier to destroy, no floor zone needed | 09508d2a | "hazards should be easier to blow up. they don't need a big zone drawn on the floor. the objects should be obviously destroyable." | Groups with the two hazard items above. |
| Splash screens don't match mission/op/district | 933941eb | "splash screens should reflect the correct mission and op and district." | Same root cause as 7c982cdf (wrong mission name on loading screen). |
| Art gallery: no click-to-enlarge preview | 239269dd | "I SHOULD BE ABLE to click on new art and get an enlarged preview. without leaving this screen." | |
| No nudge to explore/destroy cameras | aef55fec | "we need to entice the user to explore a little bit for the cameras. it isn't entirely clear that i'm supposed to go destroy the cameras." | |
| Top-down is default camera; wants shoulder/chase default plus 'T' to cycle | 8b22bd88 | "why is top down the default view? the default view should be shoulder or one of the chases. whichever is better. we need to support changing cameras with 'T'" | Two asks: default camera + a 'T' cycle control. |
| Equipped power still selectable in another slot | b811d079 | "if a power is already in a slot, it shouldn't be available for selection on the next slot. make this intuitive to use." | |
| "To Metr0niks" button unclickable, reason hidden behind menu at some aspect ratios | 4696b607 | "i'm trying to click \"To Metr0niks\" but i can't. it's because i haven't finished the onbaording and equipped all powers. that should be clear to the user. right now the mssage is lost behind this menu at certain aspect ratios." | Layout bug at certain aspect ratios plus unclear messaging. |
| Something renders weird (no detail) | 21b90244 | "this is rendering weird." | No further detail given; needs follow-up with player or repro from build/level context. |
| Spooky J doesn't teach/remind the perfect-hit timing on ticks | 44dfcb32 | "spooky J should tell the user to hold RMB and let go for a perfect hit when they first see ticks approaching. right now he just repeats the info to dash. regardless if onboarding or not, if the user gets hit by ticks a lot spooky J should remind them to dash the ticks off." | Onboarding VO/trigger ask. |

## Rule asks (kr0 decides; flagged, not decided)
- Drone bullet range/falloff behavior (speed and damage decay over distance) — gameplay tuning rule, report 543ed50c.
- Vault reminder trigger conditions (time since last visit, or hurt threshold) — new UX rule, report 4cb4305d.
- Hazard destructibility: remove floor zone telegraph, make hazard objects themselves read as destroyable — could be a hazard design rule change, report 09508d2a.
- Default camera change (top-down → shoulder/chase) plus new 'T' camera-cycle keybind — control/UX rule, report 8b22bd88.
- Camera-nudge mechanic for cameras objective (entice exploration) — could be onboarding/pacing rule, report aef55fec.
- Spooky J's onboarding dialogue trigger for ticks/perfect-hit, and whether it repeats outside onboarding — dialogue/rule scope, report 44dfcb32.

## Duplicates
- Hazard clarity/destructibility/juice: 5f156e16, 09508d2a, bb87ab33 (one theme: hazards need to read as hazards, be easier to blow up, and feel better).
- Mission identity shown to player: 933941eb, 7c982cdf (splash/loading screens show the wrong mission/op/district name; 7c982cdf gives the concrete example: "First Light" shown during "Liberate").
