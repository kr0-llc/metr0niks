---
name: metr0niks-review-desk
description: Review Desk is kr0's ONE page for all marks AND all art (since 2026-11-08 incl. Reference Sheets tabs, sounds, All art gallery); old pages are read-only history
metadata:
  type: project
  modified: 2026-11-04T08:50:42.657Z
---

Review Desk: https://claude.ai/artifact/6S6MyiRjLNSRHEcPCYNx9i (kr0 asked 2026-11-04 to consolidate every page needing marks/comments). Source: `review/README.md` on main (5f28f6d), built by `tools/review/build.mjs` from art specs in spec/drafting/review, `lore/_proposed`, `content/text/_proposed`, Proposed decision rows, `review/questions.json`, proposals.md section 3, plus a Canon gallery and a Library tab of old pages.

Marks: db collection `marks`, doc id = item id (`art-asset-036`, `lore-char-dz33`, `text-…`, `dec-lore-d1`, `q-…`, `call-…`, `canon-…`), fields mark, note, keep (starred images), rev, at. Read with ArtifactData list (out_dir) then `npm run review:apply -- <dir>` (writes review/marks.json + feedback/human/<date>-review-desk-marks.md).

Republish: `npm run review:build` then Artifact publish `.cache/review/dashboard.html` with `url` = the desk (keeps db). ~4 MB with thumbnails.

Superseded (read-only, links in review/library.json): Reference Sheets F8uDKj1rCLpBJydcgUmspU, megacity marks FzRFsJKBWoUE2rwdtiw5jv, crew r1 T8h1bF2bPqigWzee6aY5K7, UI review Mtp1t3PtjXwtA7MKQwGgf7, Scenario spend WU5sZEGV824EGNNWKWPpbZ, music XpSsAarVnD3xXhjaPQ8Hv1, bake-off EVE67dBf8czx2HtEq1rBNW.

**2026-11-08 (kr0: "make review desk do everything, in 1 place"):** Reference Sheets page folded in: tabs Reference sheets (ids 002..016, c0xx), Ink and originals (h-*), Sounds (s-*, playable synth tools/review/synth.js, field `source`), old questions (q-audience etc.) from review/reference.json; plus All art gallery (gal-<folder>, every art/ folder, sprites 1 frame, cap 24). Old page's 64 marks copied into the desk db with same ids (q-tester-builds kept desk's). Old page has a Moved banner. Page ~11.5 MB; keep under 16 MB.

**Why:** too many scattered artifacts; kr0 wants one place all agents can add to.
**How to apply:** never build a separate marks page; put items in their repo source and republish the desk. Related: [[metr0niks-review-marks]].
