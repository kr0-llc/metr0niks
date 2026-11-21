# Review: stun juice (GDD-D159, view layer), 2026-11-20, round 1

Scope: Runtime/Feel/{StunFx,FeelCues,HlFeel,HlSynth}.cs, Tests/HardlightStunFeelTests.cs (staged). No Sim/ file in the diff.

## Must-fix
None.

## Nice-to-have
1. HlFeel.cs:204 - `CameraFx.PushToward(..., 1.4f)` runs whenever `cue.HitStop > 0`, before `FeelSettings.HitStop()` is applied, so reduced effects (F8) still get the lens push while the hold is dropped. Gate it on `!FeelSettings.Reduced`. It also replaces (does not add to) any push the Perfect's own hit set that tick; capped at 2 m, so harmless.
2. HlFeel.cs:202-205 - a Perfect that kills the enemy still holds and punches (Stun.OnStagger returns early on a dead target, but the cue's HitStop does not). Confirm in a capture that the kill beat plus the 5-frame hold reads as one, not as extra lag; consider dropping the beat when the enemy is not alive.
3. StunFx.cs:171 Crackle - gap is keyed on Time.unscaledTime: fine, but with a pile through three cops only the first crackle plays (intended). Add a test pinning `CrackleGap` if you want it guarded.
4. StunFx.cs:ViewOf uses `foreach` over `Actors.EnemyViews`; once per onset, so fine, but if EnemyViews is typed as IEnumerable it boxes an enumerator. Check the type.

## Checked, clean
- Halo lifetime: Update parks a slot when the enemy is missing, dead or Stag <= 0, and on any raid change (Clear). Warden leg-break stagger (V 0, Stag 2.5) gets a small halo, no hold.
- Allocation: Slots, LineRenderers, buffers and 4 materials made once; Draw and Update allocate nothing. 13th stun takes the oldest slot (largest T).
- RateGate: StunFx owns its own RateGate (slot 0); the crackle is not an Sfx, so the 127/128 table limit holds.
- Audio: crackle volume is 0 under AudioGate.Muted and multiplied by Audio.Master (includes HlGame.EffectsVolume).
- Stacking: hold is max()-ed into HitStop (<= 5 frames, FeelSettings cap); FOV punch -6 (Perfect) + -1.5 = -7.5, inside the -9 clamp and shallower than the Tandem's -8; Gate gives one beat per pilot per tick and none under a Tandem.
- Co-op: hold and punch zeroed when e.B != localIdx (FeelCues.cs:208-212); halo, sparks and crackle show for everyone, which is right.
- Determinism: nothing reads or writes sim state; Hash() is view-only; Time.deltaTime only drives the halo.
- Rule gaps vs D159: pile Perfect 1.5 s and Juggernaut 1 s both read as big (pile pilot); Tandem 2.5 s big; other heavies' 1 s small; whiff is a Miss via the grade (test present). No gap found.
- Doc: hardlight-tdd.md still needs the StunFx contract the juicer note lists (verifier or gdd-keeper).
