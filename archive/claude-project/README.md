# Claude project copy (2026-11-10)

kr0 (2026-11-10, before moving from Windows to Ubuntu): "lets store everything we can in git."

The Claude project itself (threads, project memory, project files, artifacts, the Review Desk and its marks) lives on claude.ai and follows kr0's account to any machine. This folder is a git copy so nothing depends on that:

- `memory/`: the project memory files as of 2026-11-10 (`MEMORY.md` is the index). Point-in-time; the live store is the project's memory.
- `project-files/`: every file in the project's shared folder that was **not already in this repo** byte for byte (47 of 129 files, about 36 MB). The other 82 are already checked in under `art/`, `research/` or `design/`.
- Review Desk marks are already in git: `review/marks.json` and `feedback/human/*-review-desk-marks.md`.
- Work that existed only on the Windows PC is on GitHub as branches `backup/windows-2026-11-10/*` (see `research/2026-11-10-machine-migration.md`).
