# Player feedback triage, 2026-12-01 (desk)

Two new hardlight reports: the city map's BACK TO GARAGE button styling/hover ask is already landed per commit b0b17f951, while the first-equip frame render glitch remains open and needs a repro.

Routing: the coordinator passes each group to its thread (feedback/human/web/2026-12-01-triage-desk-3-groups.json). Run by the Project Desk; kr0 can ask for a re-run.

## Blocker

None.

## Bugs

| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| First-equip frame renders wrong | e30d9050 | "when first equiping the frame, it looks like this. we should show the frame correctly rendered." | Metr0niks hardlight, HardlightRaid scene, garage (not in a raid), LinuxEditor dev build. No attached image/log to pin the cause; BOARD.md already tracks this as open, needs repro (`tools/desk/repro`). |

## UX

| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| BACK TO GARAGE button styling/hover | b4ff8918 | "the back to garage should read as major action button in pink like the others. hovering it, makes the garage in the map blink yellow." | Metr0niks hardlight, HardlightRaid scene, citymap (not in a raid), LinuxEditor dev build. Already fixed per commit b0b17f951 and BOARD.md: button is now a major pink button and hover blinks the garage marker. |

## Rule asks (kr0 decides; flagged, not decided)

None.

## Duplicates

None — the two reports are distinct themes (city map button styling vs. garage equip rendering).
