---
name: metr0niks-six-concepts
description: Metr0niks concepts round 2026-11-01: kr0 picked Hardlight Raid + Netsight map; art boards in 3 looks; links
metadata:
  type: project
  modified: 2026-11-01T00:14:49.698Z
---

On 2026-11-01 six whole-game concepts were pushed to main in `design/concepts/` (README has comparison + 19-item backlog): 1 Hardlight Raid (third person), 2 Twin Seat (two-seat cockpit, first person), 3 Skyline Cut (2.5D side-on), 4 Netsight (asymmetric hacker net view), 5 Redline Transit (transforming chase), 6 Cold Boot (tactics, cinematic cuts). Key art in `art/concepts/` (Scenario project "Metr0nik", proj_Qey5XfhNQ5eSm5cbRWQvUR9D, Gemini 3.1). Workflow notes: `research/2026-11-01-design-workflow-notes.md`.

Phone preview page (artifact): https://claude.ai/artifact/P5C7gFMfyuayeEuSEZe5Xx

Claude's pick: Hardlight Raid with Netsight's hacker as a voiced solo story character; Skyline Cut as second prototype. Open questions to kr0: which two cameras, which hacking way (look only / light verb / role), shared or separate solo and co-op campaigns.

**Why:** next threads (prototype slices, story fold-in) start from kr0's pick.
**How to apply:** read the README backlog before planning; kr0's design constraints are in MEMORY.md.

**Update 2026-11-01 00:52:** kr0 picked **Hardlight Raid with Netsight's hologram as an overview map where crew powers are played; every co-op player gets their own mech**. Direction: `design/concepts/hardlight-netsight.md`. 19 art boards (garage, level, gameplay, Netsight map, enemies, players) in neon noir, ink (from the ink prototype art in `art/ink/`) and painterly cel: `art/boards-hardlight/`, phone page https://claude.ai/artifact/JLHnbCQMRkqpTyNXHWFyuP. Open: which look, and which map way (A tactical overlay, B uplink nodes, C quick-cast minimap). Scenario plan allows only 7 parallel jobs.

**Update 2026-11-01 02:30, ink PoC:** `unity/Assets/Scenes/InkPoc.unity` + `unity/Assets/InkPoc/` (reusable look in `InkPoc/InkRender/`). Verdict 55 to 60% fidelity to the ink boards; findings `research/2026-11-01-ink-poc-findings.md`; summary page https://claude.ai/artifact/1Ks6Zm2BDsB3p2geeFAcWA. Workflow: shader stack + Scenario image-to-3D (Tripo P2, 240 CU) beat primitives; Blender not needed for the look, only optional for segmenting AI meshes. Next experiment: generate the mech in parts. glTFast 6.20.0 added to the Unity project. Note: one Unity Editor on kr0's PC is shared by all threads; coordinate Play mode.
