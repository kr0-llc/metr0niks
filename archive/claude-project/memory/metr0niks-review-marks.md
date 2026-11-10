---
name: metr0niks-review-marks
description: Every review/marks page must let kr0 mark keep/fix/drop + note directly in the page, saved via Artifact db so Claude reads them
metadata:
  type: feedback
  modified: 2026-11-02T19:12:34.877Z
---

kr0 (2026-11-02 19:10Z): "include way to include mark directly in the doc always."

**Why:** copy-paste marks pages were friction; kr0 marks from anywhere and expects Claude to pick them up.
**Superseded 2026-11-04:** use the single Review Desk, see [[metr0niks-review-desk]]; the pages below are read-only history.
**How to apply:** every review page declares the `db` capability, has keep/fix/drop (or keep/rename/drop for names) buttons plus a note box per item, saves to collection `marks`, shows "Saved" and a marked counter. Claude reads marks with ArtifactData (list `marks`) and transcribes them verbatim into specs and `feedback/human/`. Rule is in `art/README.md` section 4. Current megacity round 1 marks page: https://claude.ai/artifact/FzRFsJKBWoUE2rwdtiw5jv. Related: [[metr0niks-art-reference]].

Hardlight Reference Sheets (F8uDKj1rCLpBJydcgUmspU) moved to db marks 2026-11-02 with a Concepts tab; doc ids `012`.. for units, `c020`, `c018b`.. for concepts.
Sounds tab (2026-11-02 ~20:00Z): 60 sounds play in-page via a JS port of HlSynth.cs; marks ids `s-<slug>` (e.g. `s-wave-horn`) with an extra `source` field (synth|unity|file; unity/file are placeholders kr0 wants wired later).

Reference sheet update 2026-11-03: new tabs Ink, Originals (handoff art: Tim-o originals, ink prototype boards, screenshots, first pitch art) and Questions. Marks doc ids in collection `marks`: `h-<image-slug>` (Keep as canon / Fix / Drop + note) and `q-<slug>` (board questions: audience, story, netsight-values, boss-blackout, roster-lore, warden-clash, gov-colours, phones, tester-builds, index-test). Read them with ArtifactData; kept originals then go to canon via the art specs. Page source is in a scratchpad only (9 MB with base64 images); the live artifact is the source.
