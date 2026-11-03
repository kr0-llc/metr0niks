# Metr0niks board

Read first, update last. One page: the full detail of every plan and note up to 2026-11-03 is in [archive/board-2026-11-03.md](archive/board-2026-11-03.md).

## Goal

Build Metr0niks in Unity (`unity/Assets/Hardlight`, shared rules in `unity/Assets/Core`). `design/gdd.md` is the rules and describes Hardlight only; the voxel game is frozen in `design/legacy/` and `unity/Assets/Legacy/`.

## Next for the crew (from the GDD rewrite, GDD-D74, D75)

| Task | Who | Notes |
| --- | --- | --- |
| Blackout rule: every enemy in a 24 m circle shuts off for 10 s, drones fall, bosses shut off for 3 s | architect, implementer, juicer | The sim still blinds. Needs a test per rule. |
| Netsight abilities: hand of three picked and upgraded in the garage (Mk II 35, Mk III 70; cost down 15% a level), in the save | architect, implementer | Values are proposed; kr0 may prefer effect upgrades |
| Remove the Structural mark id from the code | implementer | Kept as a dead id in `Bandwidth.cs` and the save |
| Sector condition Blackout renamed Night | implementer | Core `Levels` |
| `level-design.md` and `city-planning.md` match the GDD (five bands, generated district) | architect | Both still describe the voxel map and the megacity |
| Lore ids for the roster names (riot drone, police walker, rooftop sniper, tick drone) | kr0 decides, then architect | `design/proposals.md` |

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| Hardlight music and sounds | `Runtime/Feel/HlMusic.cs`, `Runtime/Ui/BriefingScreen.cs`, `Resources/HlAudio/`, `Tests/HardlightMusicTests.cs`, hooks in `HlGame.cs` | On main (ac03d27), not yet compiled or tested in Unity. Waiting on kr0's marks at https://claude.ai/artifact/XpSsAarVnD3xXhjaPQ8Hv1 and the lead's clip bank |
| Hardlight lab (movement and combat) | `unity/Assets/Hardlight/Lab/`, `Tests/Lab/`, `Scenes/HardlightLab.unity`; notes in `feedback/human/lab/` | Pushed; waiting for kr0's play and notes |
| Hardlight UI review (design only) | none | Page published 2026-11-03: https://claude.ai/artifact/Mtp1t3PtjXwtA7MKQwGgf7 . Moving to a project in another organization; start from `research/2026-11-03-hardlight-ui-review/HANDOFF.md`. Waiting on kr0's picks |
| Hardlight phase 2 | none yet | Plan: `decisions/2026-11-02-hardlight-phase-2-plan.md`. Roster (sniper, tick drone, Bulwark, wave-3 boss), legacy split, Netsight redesign and mech 6.5 m are built; items pack A and QA passes continue |
| Shared rules core (TDD-D26) | `unity/Assets/Core/**` | Accepted by kr0, built through stage 6: `decisions/2026-11-02-shared-rules-core.md` |
| Metro Lab (generative metropolis) | `unity/Assets/MetroLab/**` | Paused. Expansion, scale and ink pass Done (2026-11-02, EditMode 532/532) |

## Open for kr0

- Audience, player fantasy and what makes it fun; the story's names and whether the climb ever stops resetting; accessibility beyond reduced effects (`design/open-questions.md`).
- Netsight upgrade values, and the boss resistance to Blackout (3 s).
- Lore ids for the roster; the Warden name clash (crew frame vs boss); government colours (lore says white, blue and sodium orange; art canon is red units).
- Phones (GDD-D58) is still Proposed.
- Gemini key fails at the cloud proxy, so `lore:cowrite` and `art:gemini` have made no live call.
- Where tester builds go (itch.io suggested), and which Unity Cloud project hosts Relay.

## Last 5 decisions

- GDD-D75 (2026-11-03, kr0): Netsight abilities picked and upgraded in the garage; bosses resist Blackout; story in scope (Metr0polis, State and Megacorps).
- GDD-D74 (2026-11-03, kr0): the GDD is Metr0niks, Hardlight only; voxel content in `design/legacy/`; Structural mark removed; Blackout redefined; procedural maps in scope.
- GDD-D72 (2026-11-02, kr0): Tab toggles Netsight; camera views in Settings; mech 6.5 m.
- GDD-D59 to D67 (2026-11-02, kr0): death reset for the prototype, new seed every game, half scrap on normal kills, pods expire, one enemy roster, names kept.
- TDD-D26 (2026-11-02, kr0): one shared rules core with Hardlight as the reference.
