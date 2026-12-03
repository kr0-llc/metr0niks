# Shared packs (kr0 2026-12-03)

The paid packs and the built SailOut levels are not in git (Asset Store licence, 17 GB). One master copy lives outside every checkout, and each
worktree that needs it holds symlinks to it. A thread that wants SailOut levels, the Foundry or the Neon art in its Editor runs:

```bash
npm run packs:link                      # this worktree's unity/Assets gets symlinks to the master
npm run packs:link -- --only FlatKit    # just some of them
npm run packs:status                    # what the master holds and what this checkout has
```

- **Master:** `~/Developer/Metr0niks-packs` (`HL_PACKS_DIR` overrides). Same layout as `unity/Assets`: `_DLNK`, `FlatKit`, `Frame_M_BW`, `Protofactor`,
  `_IndustrialZone`, `SailOut/Levels`, each with its `.meta`. The metas travel with the folders, so GUIDs, and every level scene that points at pack
  assets, are the same in all checkouts.
- **Seed:** `npm run packs:seed -- --from <unity dir>` copies whatever the master lacks out of a checkout that has it. It never overwrites and never
  touches the source. Seeded 2026-12-03 from the SailOut worktree (`dazzling-mclaren-c8f927`).
- **A real copy is never replaced** by `packs:link`. `--replace` swaps it for a link (close that checkout's Editor first).
- **Git** ignores the names with and without a trailing slash, so the links never show in `git status`.
- **utest** leaves these folders out of its runner folders: tests need no pack art, and each runner would otherwise import gigabytes.
- **Every Editor on a linked checkout imports the packs into its own Library** (long the first time). Unity Accelerator (below) shares that work.
- **Builders write through the link** (`Build Scene`, `Build Foundry v2` write `SailOut/Levels`), so a rebuilt level shows in every checkout at once.
  Keep to the SailOut Editor lock (`/tmp/claude-1000/so-editor.lock`) when building.
