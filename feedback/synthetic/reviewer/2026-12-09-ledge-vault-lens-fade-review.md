# Review: ledge vault (GDD-D284), near-lens fade, roof-route pad check (2026-12-09)

Reviewer, one round. Diff `origin/main..HEAD` (3b222baa7, 780c72852). Read cold against GDD-D284, `design/proposals.md` (mech map guide), `design/city-planning.md` section 15 and the Unity sim. No tests re-run (the caller reports the sim-tier classes green).

**Rule check.** The code matches GDD-D284: 3 m on the ground (`LedgeUp` 3.01), 1.5 m in the air, 0.4 s apart, one vault per airtime, no heat, jet not spent, never for NoDash (siege treads), `Over > 0` or `ShoveT > 0`, the cap at `JetFromY + JetApex` (15.4 m). **Determinism is clean.** It runs on the voxel grid (`FloorAt`/`Blocked`). `Math.Sqrt` and `Math.Sign` are IEEE-exact. Nothing iterates, reads the clock or touches Unity. The hash term is gated on `LedgeUsed` and placed in a fixed order, and protocol 151 is bumped. A vault cannot go through a ceiling: there is a headroom check, and `MoveBody` stops `vy > 0` at a ceiling. It cannot go into a wall either, because the horizontal move still goes through `TryAxis`. Dead mechs, `TruckMech` and NoClip are all excluded.

## Must-fix (back to the implementer once)

1. **A partner's vault plays at my feet (co-op feel bug).** `Runtime/PilotScope.cs` `MechOf` does not list `HlEv.LedgeVault`, so `HlFeel` falls to `Feet(raid, local)`: every partner vault sounds, bursts and shakes (trauma 0.02) at the local mech. Fix: add `LedgeVault` to `MechOf`, next to `Jet`. Also add it to the `HlFeel` position switch at line 326 (`return new Vector3(e.X, e.Y, e.Z)`).
2. **Revive and teleports do not re-arm the vault.** `RaidRevive.ReviveReset` resets `JetReady` and `AirDashReady` but not `LedgeReady` or `LedgeCd`. A mech downed mid-hop is revived with `Grounded = true`. `wasAir` is then false, so the mech cannot vault until its next real airtime. `RaidDev.DevTeleport` and the Convoy reset (`RaidConvoy.cs:207`) have the same gap. Fix: set `LedgeReady = true; LedgeCd = 0` in those resets (hash-neutral until a vault fires). Add a test.
3. **The chaining test does not test chaining.** `OneVaultAnAirtime_NoClimbingAWallByChaining` builds a plain 5 m face (the 2-column block at `Wall..Wall+1` goes up to +5), so it only repeats `ALedgeTallerThanAStorey`. Replace it with real cases:
   - a 2 m step with a 1.5 m lip right behind it, reached in one airtime: expect exactly one vault;
   - a second vault blocked by `LedgeCd`;
   - "no room on top" (a wall over the ledge);
   - "no headroom" (a low ceiling over the mech);
   - after a ground vault, heat unchanged and `JetReady` still true;
   - a shoved mech never vaults.
4. **`design/prototypes/hardlight-tdd.md` is not updated.** The slice adds a sim rule, a hash term (`0x7A17`, gated on `LedgeUsed`), an appended `HlEv`, protocol 151 and a new shader global (`_HlNear` in `HlOcclusion` and `HlScreen`), and none of it has a row (GDD-D82). Add one.
5. **Exploit-hunter pass (for the orchestrator, not the implementer).** `design/proposals.md` adopted candidate 5 "only after the roof-camping fix and an exploit-hunter pass". The camping fix is argued in the D284 row, but no exploit-hunter run is recorded. One open lead: the "room on top" probe (`Blocked(ax, az, lip, ...)` 1 m ahead) and `FloorAt`'s max-of-footprint floor let a mech stand on a 1-voxel sill. That makes a facade with protrusions every 3 m or less (balconies, AC units: M2 now asks for these in the 4 to 12 m band) a heat-free ladder. It adds no new apex, but every rung is free. A 2 to 3 m crate is also now a free perch out of walker reach (`NavMaxUp` 1). Run exploit-hunter on both. If kr0 wants ledges at least a footprint deep, the probe should test the mech's whole landed footprint (about `X + sx * 2r`).

## Minor (next slice's plan)

6. **Fun risk: accidental vaults.** `LedgePush` 0.3 fires at about 17 degrees into a face. A pilot sliding diagonally along cover with a 2 to 3 m crate or parapet will pop up out of cover mid-fight. Ask game-feel to try 0.6 to 0.7 (about 35 to 45 degrees).
7. **A vault on the landing tick drops `Landed`.** `tryLedgeVault` runs before the `Landed` emit and clears `Grounded`, so a jet that lands against a ledge and vaults in the same tick loses its landing dust and shake. Move the emit above the vault call.
8. **The near fade never fully clears in ink and neon.** `HlClipColour` scales `o` by `(1 - _HlFade.y)`, so with the see-through on, a surface 1.2 m from the lens keeps an 18% halftone ghost. `ScNearClip` in `HlScreen` clears fully. M4 says "fully by 1.2 m". Either clip the near term without `keep`, or reword M4. M4 also says "whatever comes within 3 m", but `HlInkLit` only clips materials with `_SeeThrough` on and not street faces. Say so in M4.
9. **Duplicate apex formula.** `Raid.JetApex` duplicates `RelaySites.JetPeak(Move.JetVy, Move.JetTime, Move.JetGravity, Move.Gravity)`, which `RaidRelays` already uses. Call that instead, so the cap and the relay lint cannot drift apart.
10. **Fragile pins.** `TightRoof` pins two roofs by coordinates (194,395 and 294,280). A map edit that moves them fails with a misleading "no clean pad" message. Pin by route index and step instead, or say "pinned tight roof moved" in the message.
11. **`BOARD.md` still says "Next new decision row: GDD-D284".** It should now be D285 (the verifier's board update).
12. **The autopilot now vaults** (it steers into ledges). The nightly autopilot extract rates and timings may shift. Note it in `tuning-runs/` at the next nightly.

HLSL read check: no syntax or semantic problems found. `_HlNear` is declared once per compile unit: `HlScreen` includes `HlKrew.hlsl`, not `HlInk.hlsl`. The Varyings TEXCOORD slots are unique. The local `const float m[16]` matches the existing `HlBayer`. The shadow caster is untouched, so near pieces keep their shadows.

## Open questions for kr0 (if they stay open after the fix pass)

- Should a 1 m sill or balcony count as a vaultable ledge (facade ladders), or must a ledge hold the mech's footprint? (item 5)
- How far into a ledge must the pilot push before it vaults (`LedgePush`)? (item 6)
