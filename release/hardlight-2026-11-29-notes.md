# Hardlight 2026-11-29: Parallel Multi-Platform Build & Delivery Pipeline

## Architecture Overview (kr0 Directive 2026-11-29)

1. **`metr0niks.web.app` (Firebase Hosting)**:
   - Solely the web experience (WebGL, Google cloud save, guest mode, telemetry).
   - Removed direct desktop zip bundling and UI download buttons from the web app.

2. **itch.io (`kr0nies/metr0niks`)**:
   - Primary distribution for desktop standalone builds (`windows-hardlight` and `linux-hardlight`).
   - `web-hardlight` dropped from itch.io (WebGL runs solely on `metr0niks.web.app` and local server).
   - Testers receive binary delta updates (~15 MB uploads) via the itch.io app.

3. **Parallel Build Pipeline (`tools/playtest/build.sh --parallel --with-web --push kr0nies/metr0niks`)**:
   - Uses 3 dedicated target-pinned worktrees on `kr0-linux`:
     - `~/Developer/Metr0niks-build-win` (pinned to `StandaloneWindows64`)
     - `~/Developer/Metr0niks-build-linux` (pinned to `StandaloneLinux64`)
     - `~/Developer/Metr0niks-web` (pinned to `WebGL`)
   - Eliminates Unity platform-switch re-import thrashing.
   - All 3 builds run concurrently in background processes, cutting total build time to ~4.5 minutes.
   - Linux preflight gate runs immediately after Linux64 compiles.
   - Pushes `Hardlight-Win64` and `Hardlight-Linux64` to itch.io in parallel.
   - Deploys `Hardlight-WebGL` to Firebase Hosting.

4. **Auto-Deploy Trigger**:
   - `metr0niks-autodeploy.timer` invokes `autodeploy.sh` on changes to `origin/main`.
   - Runs parallel build, preflight verification, itch.io push, and web deployment automatically.
