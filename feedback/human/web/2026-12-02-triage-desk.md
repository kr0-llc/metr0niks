# Player feedback triage, 2026-12-02 (desk)

Five new Hardlight reports: two overlapping asks to remove unspecified on-screen messages, a missing interaction prompt, a citymap layout overlap, and a request to match the Metr0niks logo's pink zero styling to the website.

Routing: the coordinator passes each group to its thread (feedback/human/web/2026-12-02-triage-desk-groups.json). Run by the Project Desk; kr0 can ask for a re-run.

## Blocker
None.

## Bugs
| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| Interactable prompt not visible | 70732977 | "this interactable should be more obvious when i stand next to it i don't see a hold E indicator." | Hardlight, HardlightRaid, level 1 · Undercity. Hold-E prompt missing or not showing near an interactable; no error lines logged. |
| Citymap layout overlap | 17c0f764 | "do a design layout review of this screen. some info is overlapping. fix the layout" | Hardlight, citymap screen (not in a raid). UI elements overlapping; player asks for a layout review, not just a one-line fix. |
| Logo zero doesn't match website | 20c483f5 | "The metr0niks label needs to match what we use in the website. the zero should be a pink zero with pink slash. check the metr0niks webpage play.kr0.space/metr0niks" | Hardlight, title screen (not in a raid). Current in-game wordmark's zero doesn't match the website's pink-zero-with-slash styling. |

## UX
| Item | Id | Player's words | Notes |
| --- | --- | --- | --- |
| Unclear on-screen messages flagged for removal | 3fd17365 | "we don't need show these messages." | Hardlight, HardlightRaid, level 1 · Undercity. Doesn't name which messages; likely same complaint as aa9659f4. |
| Unclear on-screen info flagged for removal | aa9659f4 | "remove this info. it's not necessary to show." | Hardlight, HardlightRaid, level 1 · Undercity. Same ambiguity as 3fd17365; needs a follow-up to identify the exact HUD element. |

## Rule asks (kr0 decides; flagged, not decided)
- Whether to remove the unnamed on-screen messages/info in the Undercity raid (3fd17365, aa9659f4) — unclear what element is meant; may need a follow-up or a screenshot before acting.
- Whether the Metr0niks wordmark's zero should include a pink slash to match the website (CLAUDE.md currently only specifies the zero is pink, `#ff4f9a`; the slash detail isn't documented) — confirm before making it canon.

## Duplicates
- 3fd17365 and aa9659f4 are the same theme: both ask to remove some on-screen message/info during the Undercity raid, without naming it.
