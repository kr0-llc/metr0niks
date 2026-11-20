# Hardlight soundtrack and sound set (draft, 2026-11-02)

Drafts for kr0's marks. Nothing here is canon until kr0 marks Keep. Review page: see BOARD.md.
Generated with Scenario (project Metr0nik). ElevenLabs Music v2.5 for the hero tracks (~30 CU each), ACE-Step 1.5 for utility cues (~10 CU), Mirelo SFX 2.0 for sounds (~5 CU each). Total about 290 CU.
Lore hooks: the Krew are pink and cyan renegade hackers rebuilding stolen 8 m mechs; the State is clinical, red units and lasers; the Chop Shop garage sits under a viaduct; Netsight is the hologram map.

## Music

kr0 kept eleven of these twelve on 2026-11-20 (all but music-netsight); the kept files moved to `art/audio/music/canon/` (`README.md` there). Paths below are from the draft folder; only `music/music-netsight.mp3` is still here.

| File | Game state | Model | BPM | Length | Scenario asset |
| --- | --- | --- | --- | --- | --- |
| music/music-menu.mp3 | Title / menu | ACE-Step | 96 | 45 s | asset_kyCUkaAPbnqujBa7Uk2Ffp9r |
| music/music-garage.mp3 | Chop Shop garage | ElevenLabs | 104 | 60 s | asset_rAu9bppy5NAgUp2xZR4cQzUP |
| music/music-briefing.mp3 | Mission briefing | ACE-Step | 110 | 30 s | asset_RxxDzdebP7b1RMFNX8F4PSr1 |
| music/music-raid-early.mp3 | Levels 1-2 (Underpass, Freight Yard) | ElevenLabs | 118 | 60 s | asset_U6DTQLUhkR4EzoPZLAHrH9ET |
| music/music-raid-mid.mp3 | Levels 3-4 (Smelter Row, Glass Quarter) | ACE-Step | 124 | 60 s | asset_uYA9Qqgf2tewTMqmAL7VuDyB |
| music/music-boss.mp3 | Boss waves (wave 3 and 5) | ElevenLabs | 132 | 60 s | asset_xkpJoH7Q1fnPCBeXwJHpRSiP |
| music/music-final-level.mp3 | Level 5, Terminus Yard, the Warden | ElevenLabs | 140 | 60 s | asset_96EKM1Srepdnwqw1zv2zZZpK |
| music/music-overtime.mp3 | Overtime | ACE-Step | 150 | 40 s | asset_2vyNp7oCah3TPYvYuV1s5Qeb |
| music/music-netsight.mp3 | Netsight overlay | ACE-Step | 90 | 40 s | asset_6L47Q3NsGw46k8SikGnSDevh |
| music/music-extract.mp3 | Extraction sting | ACE-Step | - | 10 s | asset_1rKj1hXJPsFFrkCRP9oRKEKo |
| music/music-victory.mp3 | Win / run complete | ElevenLabs | - | 25 s | asset_U8VhFFYgbTsV7VyKsnu82mb1 |
| music/music-defeat.mp3 | Death / reset to level 1 | ACE-Step | - | 15 s | asset_bcdLRJpTjH2fo1FwX8ZvwuSS |

Loops: all keys are A minor (victory is A major) so cues can crossfade. Loop points are not trimmed yet; crossfade at the tail.

## Sounds (Mirelo) and the Sfx they would replace or layer

| File | Hookup (HlSynth.Sfx) | Length | Scenario asset |
| --- | --- | --- | --- |
| sfx-minigun.mp3 (canon: art/audio/sfx/canon/) | Minigun | 1.0 s | asset_muZ9yYwaHh2dcx1TNRrYQoxj |
| sfx-impact.mp3 (canon: art/audio/sfx/canon/) | Impact | 0.6 s | asset_mKHRbT25TYMFDXzYSbbc3iUT |
| sfx-kill.mp3 (canon: art/audio/sfx/canon/) | Kill, MechDown | 1.8 s | asset_FP3abyfWuJ8HctCz96aU9yG6 |
| sfx/sfx-drone-zap.mp3 | DroneZap | 0.8 s | asset_gFYDN5fKP9v4Fae9Uv8QKvHe |
| sfx-land.mp3 (canon: art/audio/sfx/canon/) | Land | 1.6 s | asset_ZaP3EaszwXj2fk5uDdUSK6g6 |
| sfx-boom.mp3 (canon: art/audio/sfx/canon/) | Boom | 4.0 s | asset_Pu8JWXHq4cvudPYJTqm8qxDP |
| sfx/sfx-dash.mp3 | Dash, AirDash | 0.9 s | asset_KbBzvYNF1c5SpHpGUp1x5WRx |
| sfx-wave-horn.mp3 (canon: art/audio/sfx/canon/) | WaveHorn | 2.5 s | asset_3jM5uoGbDbe6xJbfzoQeq6yZ |
| sfx-blackout.mp3 (canon: art/audio/sfx/canon/) | BlackoutZap, BrownoutCast | 2.0 s | asset_nAMH788Yg46F9dzzaGXChLaW |
| sfx-far-siren.mp3 (canon: art/audio/sfx/canon/) | FarSiren | 4.0 s | asset_eAJfGGf6vHbyTAJRtD2PyXcG |
| sfx/sfx-ui-confirm.mp3 | UiConfirm, UiClick | 0.8 s | asset_fffRv8dbTNwW8rhdVZUFVEuu |
| sfx-pod-take.mp3 (canon: art/audio/sfx/canon/) | PodTake | 0.9 s | asset_gk9N1F7WcxDC4afqT31aRjhM |
| sfx-scuttler.mp3 (canon: art/audio/sfx/canon/) | Scuttler pack (new, no Sfx yet) | 2.0 s | asset_nYtBxYDJCsGMdRDiqzFTq7bU |
| sfx-clang.mp3 (canon: art/audio/sfx/canon/) | Clang (Bulwark shield) | 1.2 s | asset_aCRdnHgmf9ra2sS6dSnCWJS9 |

## In-game hookup (proposal, for the Hardlight lead thread)

- Existing audio lives in `unity/Assets/Hardlight/Runtime/Feel/` (`HlAudio`, `HlSynth`, `HlAmbience`). Add a `HlMusic` MonoBehaviour that crossfades two AudioSources by game state (menu, garage, briefing, raid by level, boss on waves 3 and 5, final level, overtime, extract, victory, defeat) and ducks 6 dB under Netsight.
- Add an optional clip table to `HlAudio`: if a clip exists for an `Sfx`, play it (pitch jitter kept); otherwise fall back to the synth. That keeps the synth as the fallback and lets kr0's Keep marks decide which clips ship.
- Import: music as Vorbis/Streaming, SFX as Decompress On Load.
- Move kept files to `unity/Assets/Hardlight/Audio/{Music,Sfx}/` when the lead thread is ready.
