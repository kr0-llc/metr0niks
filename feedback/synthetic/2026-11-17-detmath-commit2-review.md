# Review: DetMath migration, commit 2 (TDD-D36, Batch 3)

Reviewer, 2026-11-17. Branch `detmath2`, `git diff e84b7c09..HEAD` (76b30823, b61b3e16, 491fb469, 0b6fe02f). Read cold against BOARD.md "Code consolidation" Batch 3, TDD-D36 and `research/2026-11-16-hardlight-code-review.md`.

**Verdict: pass with changes (small).** The sim migration is correct: every replaced call is equivalent, and nothing is left that the ban misses in practice. The open items are a test pin the plan names but the hand-off leaves out, a fingerprint claim the code does not back, and small Net/UI and doc fixes. No rule changed, no Player moment, no scope creep.

## Checked and correct

- **All 90 call sites** (Raid, RaidBoss, RaidBulwark, RaidCombat, RaidEnemies, RaidSniper, RaidTick, PilotInput). `Atan2` keeps `(y, x)` at every site, and so does the heading convention `Atan2(dx, dz)`. Arguments are radians everywhere, and the three degree sites (`InArc` halfDeg, knock-pull cone, `MoveFromCamera`) convert with `DetMath.Pi / 180f`. Signs are kept, including `Atan2(-Nx, -Nz)` and the `Atan2(Sin(d), Cos(d))` wraps. Each change from a double to a float intermediate is a re-record cause, not a rule change.
- **CityGen pylons**: I checked the bits myself. `(float)cos/sin(pi/4 + i pi/2)` gives `0x3F3504F3` / `0xBF3504F3` with the signs (+,+), (-,+), (-,-), (+,-) for i = 0..3, and that matches `ca`/`sa`. No Gen pin moves.
- **`Q16`**: `Math.Round(float)` binds to `Math.Round(double)`, which is exact, and its result is a float-valued integer. Below 2^24 it is exactly representable, and above that the float was already an integer, so `(float)` round-trips exactly. `ToInt` is `(int)v` in range, so every in-range input gives the same int as before. Ties stay ToEven. NaN now gives 0 instead of a CPU-dependent value.
- **`AngTo` with `DetMath.Atan2` = +/-`Pi` (3.1415927f > Math.PI)**: the two `while` loops run one after the other, so this cannot loop forever. The old `(float)Math.Atan2` already returned the same float.
- **Net**: the payload is `Id|Protocol|MathTag`. `RefuseReason` takes the text before the last `|`. A protocol-7 payload `Id|7` gets `V|`, another build gets `V|`, an empty payload gets `V|`, and the same Id and Protocol with another tag gets `M|`. A protocol-7 host refuses a protocol-8 client with `V|`, which old clients understand, so backward handling is fine. `NetErr.MathMismatch` is appended at the end, and an old peer would fall to `default` text. `Hardlight.Net.asmdef` already references `Metr0niks.Core`, `??=` is C# 8 (Unity 6 is C# 9), and `NetCoreTests` already has `using Metr0niks.Core`. I see no compile error.
- **Build script**: `PlayerSettings.GetAdditionalIl2CppArgs()`, `SetAdditionalIl2CppArgs(string)` and `GetScriptingBackend(NamedBuildTarget)` all exist in Unity 6 (from the API reference; not compiled here). The args are read before `try` and restored in `finally`, so a failed build or an exception still restores them, and the restore runs before `SaveAssets`. The early `return` on missing shaders comes before anything is changed.
- **Protocol pins**: all five places now say 8, and no 7 pin is left in the code.
- **`npm test` passes** on HEAD.

## Findings (most severe first)

### 1. Medium: `HardlightCoopReplayTests` pins move but are left off the re-record list and have no cause line
`unity/Assets/Hardlight/Tests/HardlightCoopReplayTests.cs:29` (`TandemRevivePair`) and the `ATandemAndARevive_ThroughInputsAlone` replay. These raids run 11,944 ticks and go through every migrated heading path, so they will move. The Batch 3 plan (BOARD.md:556) names `HardlightCoopReplayTests` for the commit-3 re-record. The hand-off (BOARD.md:563) marks it "Excluded (another thread)", but I find no claim on that file on BOARD. Both tests also fail on the dotnet baseline (`/tmp/claude-0/detmath2/base.txt`), so the scratch run cannot tell a DetMath move from a cross-runtime gap.
**Do:** add the same placeholder cause line above `TandemRevivePair` and put both tests on the commit-3 re-record list. If another thread really owns the file, name that thread on BOARD so the verifier does not read the failure as a desync.

### 2. Medium: the fingerprint cannot see wide-precision evaluation, yet the docs and comments say it refuses it
`unity/Assets/Core/Det/DetMath.cs:684-692` (commit 1) builds its probe from fully cast steps: `p = (float)(a*a); (float)(p + c)`. A runtime that keeps intermediates in double still rounds at every `conv.r4`, so it produces the same fingerprint. The Sim's own expressions are not cast (for example `ux * c0 - uz * s0`, RaidCombat.cs:333, and every `x*x + z*z`). Those would differ on such a runtime, and the join would not be refused. This commit says the opposite in three places:
- `HlBuild.cs:8-9` ("wide registers ... refused at the door").
- `hardlight-tdd.md` section 12 ("a runtime that keeps floats in double precision" listed as a cause the fingerprint turns into `M|`).
- The probe's own comment ("fused or wide").

This matters more because `ProjectSettings.asset:840` sets IL2CPP for Android only. Windows, Mac (including Apple Silicon) and Linux players are Mono, so `-ffp-contract=off` reaches only WebGL. Desktop agreement rests on Mono's x64 and ARM64 JIT neither fusing nor widening, which is plausible but unverified.
**Do:** add one uncast single-expression probe to `Fingerprint`, for example `h.F(a * a + c)` with no cast, and re-pin it from the model. Single precision gives the same bits as the cast form, while a fused or wide runtime gives the exact e^2. Alternatively, remove "wide" from the three places. Either way, the verifier should record `MathTag` on the Windows Mono, Mac ARM64 Mono, Linux and WebGL players.

### 3. Low: the lobby offers Retry on `MathMismatch`
`unity/Assets/Hardlight/Runtime/Ui/LobbyScreen.cs:174`. A retry cannot fix a mismatch. The implementer already flagged this, and the file is not claimed. **Do:** add `&& flow.Error != NetErr.MathMismatch` in whichever thread owns the UI.

### 4. Low: "at boot" in `design/tdd.md` is not what the code does
`design/tdd.md:30` says "Each machine hashes a fixed math sweep at boot". `HlBuild.cs:14` computes it lazily at the first payload, and nothing logs it. **Do:** log `HlBuild.MathTag` once at startup (`HlGame` or `NetLink` init), which also gives the verifier its cross-platform evidence. Also log the host's and the client's tags when `Approve` refuses with `M|` (`NetSession.cs:59`). The client's tag is never shown or logged anywhere today. Then the doc is true.

### 5. Low: the `-ffp-contract=off` flag is clang only, and the docs do not say so
`HardlightBuild.cs:61`. If a desktop target is ever switched to IL2CPP on Windows, MSVC ignores the flag with warning D9002. That is harmless, because MSVC `/fp:precise` does not contract on x64, but the docs say "every build". WebGL wasm has no scalar FMA in its baseline, so the flag is defensive there. **Do:** add one line in `hardlight-tdd.md` section 12: the flag matters for clang IL2CPP (Mac, Linux, Android), and desktop is Mono today.

### 6. Low: the host's `Hello` check does not check the math tag
`NetHost.cs:339` checks only build and protocol. `M|` therefore depends on NGO connection approval (`NetSession.cs:46`, `ConnectionApproval = true` on every path, so it holds today). The loopback rig never exercises `M|` end to end. This is a defence-in-depth note only; no change is needed this commit.

### 7. Low: small gaps in the ban
`tests/core/detmath-ban.mjs`. The file is split into lines before matching, so `Math\n.Sin` written across two lines passes. `Math.SinCos`, `Math.ReciprocalEstimate`, `Math.ReciprocalSqrtEstimate`, generic `float.Sin`/`double.Cos` and `System.Numerics.Complex` are not listed. None of these exist in Unity's BCL today, and the multi-line form does not occur in the code, so this is a guard for later. **Do (optional):** match on the stripped whole file instead of per line, and add `SinCos|ReciprocalEstimate|ReciprocalSqrtEstimate` to `FNS`.

### 8. Info
- `RaidCombat.cs:331` still has `HlTune.KnockPullDeg * (float)Math.PI / 180`, while the other two sites use `DetMath.Pi / 180f`. It is the same constant and still deterministic, so this is only a consistency nit.
- Where `Atan2`'s signed-zero result differs from Math's, it is +pi instead of -pi. For example `RaidTick.cs:112` with `Nx == 0`, `Nz > 0`. The heading is the same, but the hashed value differs. The re-record covers it.
- DetMath's 1e-6 bound holds for |x| < ~25,700. `RaidTick.cs:203` (`e.Id * 2.4f`) and `RaidBoss.cs:613` (`... + b.Id`) grow with the enemy id and pass the bound after about 10,700 ids. Past that only accuracy drops; the result stays deterministic.
- The comment on `PilotInput.Q16` (`PilotInput.cs:46-48`) overstates what it is for. Inputs are quantised once, on the sending machine, and travel as ints, so the CPU-dependent cast never caused a desync. The clamp is still worth keeping.
- `design/plans/2026-11-16-foundry-belt-build-plan.md:8` still calls commit 2 "pending". Update it when this lands.

## For the verifier (commit 3)
Re-record `Level1Solo`, `Level3Pair`, `Level1SoloWithElite`, `ScriptedWave5` **and `TandemRevivePair`** with the cause line, and also the preflight `hash3600` when kr0 says so. Compare the four dotnet values on BOARD.md:563 with the Editor's: if they match, that is the first real cross-runtime evidence. Compile the Net and Editor files first. Look for `HLBUILD IL2CPP args` in the WebGL build log.
