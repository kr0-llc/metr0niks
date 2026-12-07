# Message audit: First Light and the Undercity Uplink (2026-12-07)

kr0's Review Desk calls d33b4700 ("too many messages ... nudges only when needed"), 082e1a91 ("no TAB for Netsight, Dz33 is enough, reduce tips and Krew transmissions"), daab881c (no Dao Elite line). Read from the code on main 8969d1b2 (implementer, no play). **Cut** marks what branch wip-msg removes or gates.

## Channels

| Channel | Code | Where |
| --- | --- | --- |
| Krew card (Dz33, Dao, Spooky J) | `Ui/Comms.cs`, `Resources/Text/krew-comms.json` | top left |
| Objective strip and its readout | `Ui/ObjectiveStrip.cs` | top centre, always on |
| Centre lane toasts and calls | `HlHud.Toast`, `Ui.ToastLane` | under the strip |
| Tip card (moment tips, nudges) | `TipNudges.cs`, `Ui/TipCard` | low centre, once a device |
| Key pills (control hints) | `Ui/ControlHint.cs`, `HlHud.TickHintIcons` | centre |
| Relay and vault call-out cards | `Feel/RelayFx(.Hud).cs`, `Feel/VaultFx*.cs` | y +180 |
| Hold prompts | `HlHud` (terminal, box), `RelayFx.Hud`, `VaultFx.Hud` | at the reticle (terminal, relay) or the world point (box) |

## First Light

| Moment | Messages | Verdict |
| --- | --- | --- |
| Drop, MOVE beat | strip MOVE TO POINT; Dz33 TutMove; T pill CAMERA VIEW (8 s); MOVE pill after 10 s stall; TutMoveHelp at 30 s | kept: onboarding (GDD-D249) |
| JET DASH, SHOOT, HEAVY, BOX beats | strip line, Dz33 Tut* line, pill after a 10 s stall, Help line at 30 s; box: world HOLD E ring | kept: onboarding |
| SCOUT | strip SWITCH ON NETSIGHT; Dz33 FlScout; TAB pill NETSIGHT VISION at once | **Cut:** the pill waits 10 s without Netsight (`ControlHint.ScoutPill`) |
| Netsight open, Trace | strip TRACE THE CAMERAS; Dz33 FlCams; Dz33 FlBandwidth after the trace | kept (one line each) |
| Hunt | strip counts; Spooky J FlSnipers; vault: fallback card STATE VAULT NEARBY plus "TAB · NETSIGHT SHOWS THE VAULT" card | **Cut:** the vault TAB card (all raids) |
| Waves | centre call "Wave n incoming" / "Wave n held"; Dz33 LibWave1Hint, LibWave2Hint | kept |
| Relays at wave 3 clear (alert 1, relays needed) | Dz33 RelaysNearby (else a card) plus "TAB · NETSIGHT shows the relays" tip | **Cut:** the TAB tip |
| Moment tips | Trace R tip (once a device); overheat, Elite, crate tips (once a device, quiet when the Krew said it) | kept |

## Undercity Uplink

| Moment | Messages | Verdict |
| --- | --- | --- |
| Drop, terminal locked | strip SPLICE THE RELAYS n OF N; card "LOCKED · RELAYS 0 OF N"; Dz33 RelaysLocked; tip "TAB · NETSIGHT shows the relays" (once a session) | **Cut:** the TAB tip; the LOCKED card only when Dz33 has no line |
| First affordable power | Dz33 NetsightReady ("Press TAB for Netsight"); Bandwidth 40: tip "Bandwidth ready. TAB opens Netsight" even after Dz33 | **Cut:** NetsightReady once a device; the tip stays quiet once Dz33 said it |
| Splice | card RELAY SPLICED n OF N; strip count; Dz33 ResponseFirst/Second bark; centre RESPONSE INBOUND | **Cut:** the barks once a device and under the 12 s gap (the strip and RESPONSE INBOUND say it after) |
| Second splice, relay still needed | Dz33 RelaysNearby after 4 s (else a card) plus the TAB tip | **Cut:** the TAB tip |
| Last splice | card UPLINK OPEN; Dz33 ResponseOpen or UplinkOpen; strip HACK THE UPLINK | **Cut:** the UPLINK OPEN card only when the Krew said nothing |
| Vault near | Dz33 VaultNearby ("TAB shows it") plus a "TAB · NETSIGHT SHOWS THE VAULT" card | **Cut:** the TAB card |
| Vault cameras, cracked, sealed | Dz33 lines; cracked also the banner (cubes, pod) | gap holds them (chatter) |
| Crate | Dao CrateOpened, else toast "Salvage crate: X. Extract to keep it" | **Cut:** Dao's line once a device; the toast after |
| Elite | centre call "Elite walker inbound"; Elite tip once a device; Dao's EliteInbound | Dao's line was already off (kr0 2026-12-03); **Cut:** its dead entry in krew-comms.json |
| Alert tiers 1, 3, 5 | Dao/Dz33 Crackdown lines | 1 and 3 gap-held chatter; 5 (get out) kept |
| Ticks | Spooky J TicksInbound, TickLatched (first on the device, then 1 raid in 4) | kept |
| Crew hazard lure | Dz33 HazardLure | gap-held chatter |
| Terminal in reach | Dz33 InReach "Hold E"; HOLD E ring at the reticle | ring **moved** onto the terminal (QA U2) |
| Boss | name banner; Spooky J BossFocus 20 s after | kept |
| Refusals | toasts: Heavy not charged, dash or jets cooling, overheated, weapons offline, Bandwidth out | kept: direct feedback for a press |

## Rules after the cut

- One message per fact: the Krew line or the strip carries it; a card or tip saying the same is only the fallback.
- Tips: once a device (the seen set) and only when the pilot seems stuck; the SCOUT pill after 10 s.
- Krew chatter (`CommsQueue.Chatter`): only on an empty card quiet 12 s (`SideGap`); never held: story, onboarding, warnings, relay lines.
- Chatter that teaches nothing new (`CommsPicker.DeviceOnce`: NetsightReady, CrateOpened, ResponseFirst, ResponseSecond): once a device.

Not cut (needs kr0): the RELAY SPLICED card (a press's feedback), the vault banner, VaultRemind (own 90 s gap, 3 a raid), the Convoy race radio.
