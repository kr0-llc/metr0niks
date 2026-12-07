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
- **utest** leaves these folders out of its runner folders: tests need no pack art, and each runner would otherwise import gigabytes. It also removes
  pack links someone made in a runner (links only, never a real copy; `UTEST_KEEP_PACKS=1` keeps them): on 2026-12-07 runs 1, 5 and 6 held links,
  had 16-17 GB Libraries against 5 GB, and imported 120-195 assets a run against 3-5. Never run `packs:link` in a `Metr0niks-run-N` folder.
- **Every Editor on a linked checkout imports the packs into its own Library** (long the first time). Unity Accelerator (below) shares that work.
- **Builders write through the link** (`Build Scene`, `Build Foundry v2` write `SailOut/Levels`), so a rebuilt level shows in every checkout at once.
  Keep to the SailOut Editor lock (`/tmp/claude-1000/so-editor.lock`) when building.

## Player builds (QA 2026-12-07 Q2)

A player build cannot compile the Neon Ads pack: `_DLNK` ships editor scripts outside an Editor folder (CS0246 in `PrefabSelector.cs`). It needs only
the baked kit (`Assets/Hardlight/Resources/NeonAds`, git-ignored; bake it once after `packs:link` with Hardlight > Build > Bake Neon Ad Kit, or
`unity run . -- -executeMethod Hardlight.Runtime.NeonAdKitBake.Bake`). `tools/playtest/build.sh` and `tools/web/build.sh` source
`build-packs.sh`: before the build each project gets the kit copied in from the main checkout when it lacks it (`HL_KIT_FROM` for the web build),
and its `_DLNK` link taken out; on exit the link goes back (`packs:link --only _DLNK`). A real `_DLNK` copy stops the build and is never deleted, and so does an Editor open on that project (taking the link out under it would drop the
pack from its Library and import it again).
The Editor reimports `_DLNK` on its next open (the Accelerator serves it).

## Unity Accelerator (installed 2026-12-03)

A local cache server for Unity's import results: the first Editor to import a pack stores the result, and later Editors (other worktrees, utest
runner folders, batch runs) download it instead of importing again.

- **Service:** `unity-accelerator` (systemd, `/opt/Unity/accelerator`, cache in `/var/lib/unity-accelerator`), insecure port **10080** on
  `localhost`, dashboard on the same host. `systemctl status unity-accelerator`.
- **The `unity` CLI is already pointed at it** (`unity config accelerator localhost:10080`, a user setting), so every `unity test`, `build`, `run` and
  `open` uses it. `--no-accelerator` skips it for one run. Check: the Editor log has `AcceleratorClientConnectionCallback - connected`.
- **GUI Editors** (opened by kr0 or without the CLI): once, in Unity > Settings > Asset Pipeline > Cache Server (global), set Mode Enabled and the
  address `localhost:10080`. Projects use the global setting unless their Project Settings override it (ours do not).
- **Namespace** is the default prefix, shared by every checkout of this project on Unity 6000.6. A wrong cache hit needs an import that reads a file
  Unity does not track; if a worktree shows a stale import, rerun with `--no-accelerator` and tell the crew.
- The port listens on all interfaces without TLS or a login: block it from outside with `sudo ufw deny 10080/tcp` (the loopback stays open).
