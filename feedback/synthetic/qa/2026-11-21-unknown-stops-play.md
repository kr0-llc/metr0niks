# Unknown stops in play (GDD-D153): Chapel, Night Bazaar, Meet the Defector

2026-11-21, kr0-linux, Unity 6000.6.5f1 Editor, Play mode, Game view 1920x1080, audio muted, sandboxed save (`/tmp/hardlight-editor-save`).
Captures: `art/hardlight/playtest/2026-11-21-unknown-stops/`.

## How I got there

Op 2 (Foundry Belt: Convoy, ?, Sabotage, ?, Uplink raid) from a new campaign with op 1 done. There is no dev command that forces a stop type, so for each
type I searched op seeds (`Stops.TypeAt` at step 1), started the op, banked the Convoy as extracted (the path `HardlightUnknownStopTests` uses) and
opened the stop with `HlGame.ShowRestStop()`. After the Defector I took Plans with two real presses (`SafehouseScreen.DoTake`), pressed
Continue (`HlGame.ContinueFromRestStop`) and played into the Sabotage mission. I used god and freeze there, and spawned Bulwarks near the mech
until one was marked.

## What works

| Shot | What it shows | Verdict |
| --- | --- | --- |
| `01-citymap.png`, `09-citymap-chips.gif` | Op 2's route: the two "?" chips (amber) between the missions | Works (after fix 1) |
| `02-chapel.png` | Chapel: ASSET-077 loop playing (chapel-c, VideoPlayer prepared, time advancing), three vows, walk on, repair gated on the vow | Works |
| `03-bazaar.png` | Night Bazaar: `stop-bazaar-loop` playing, Dao's three goods with prices, repair, the route line with `[?]` | Works |
| `04-defector.png` | The Defector: `stop-defector-loop` playing, Wipe the file + two Plans cards (Riot drone, Bulwark), 1 in 10, x1.5, tier 2 | Works |
| `05-plans-press1.png` | First press: the card turns yellow, the line reads "Pay 72 scrap ... Press it again. Esc cancels." Bank unchanged | Works |
| `06-plans-taken.png` | Second press: paid (1530 to 1458), Exposed = Bulwark, Heat on, cards gone, "The officer is gone. The rain isn't." | Works |
| `07-raid-flagged-tier2.png` | Sabotage under the Plans: `Rules.WeakPoints` 2, `CrackStart` 300, CRACKDOWN TIER 2 from the start, FLAGGED chip | Works |
| `08-weakpoint-diamond.png` | A marked Bulwark with its yellow diamond | Works (after fix 2) |

Console: no errors during the run.

## Fixed (view only, no Sim change, no golden moved)

1. **The "?" on the city map did not move.** It was a static amber chip with a 17 pt "?". The "?" is now 26 pt bold, and each "?" chip breathes:
   scale up to 1.07 and up to half way to white at 1.2 Hz. Two chips are 0.35 s apart, and under reduced effects the chips stay still. The
   current step keeps the Krew pink and does not pulse. Code: `StopFeel.ChipText` / `ChipBreath` / `ChipPulseScale` / `ChipColour`, driven
   from `CityMapScreen.Animate`.
2. **The weak-point diamond was invisible in play.** The pool and alpha were right (2 active, alpha 0.6 to 0.9), but the diamond hung at
   0.75 H through the mob's middle, so the hull covered it. It is now drawn on the line to the camera, the mob's radius + 0.4 m in front of the
   body (`MobFeel.WeakAnchor`). Its line is 0.28 m (was 0.16), because it read thin over a dark hull. Neither the Defector tests nor the feel
   tests could see this, because no test renders the diamond.

Tests added: `TheDiamond_IsDrawnInFrontOfTheMobsBody_TowardTheCamera`,
`TheRoutesQuestionMarkChip_IsLarger_AndBreathes_SteadyUnderReducedEffects`; `HardlightCityMapViewTests` now checks that the "?" chips pulse
and the missions don't.

## Left

- **Card copy wraps one orphan word** onto a third line: the Wipe card ("extract."), and Bazaar weapons ("a second", "line"). The text fills
  the card edge to edge. Fix: shorter lines (kr0 / lore-writer own the copy) or a wider card. Not changed here.
- The Chapel's Swarm vow wraps "(was 0.5)." onto a third line in the same way.
- **There is no dev console command to force a stop type** (e.g. `stop bazaar`). Reaching a given stop by hand needs a seed hunt. One would
  make the next pass and kr0's own checks quicker.
- Not covered: the Bazaar buy stamp (SOLD) and malfunction shake in play (both have EditMode tests), co-op stops, and the "?" reveal on arrival.

## 2026-11-23: the slow intro and the free Chapel repair, in play

Same setup (Editor Play mode, 1080p, muted). Captures: `art/hardlight/playtest/2026-11-23-stop-intro/`.

- **Fade** (`chapel-intro-{0,1.5,3.2,4}-s.jpg`): the Chapel rises out of black, a SPACE hint shows at the bottom while the panel waits, and the panel
  and its cards fade in after the picture. Each shot pins the intro clock, but command latency puts the actual frame about 0.7 s later than its
  label, so the "0 s" shot is already part lit.
- **Space never presses CONTINUE:** at the Night Bazaar (CONTINUE enabled and selected) I pressed Space about 1 s into the intro. The panel came
  up at once (alpha 0.67 a moment later, against the normal 3.2 s wait), and the game stayed on the stop 2 s later (`bazaar-after-space.jpg`).
  At the Chapel this check proves nothing, because CONTINUE is greyed until the vow is answered.
- **Free repair:** the Chapel button reads "Repair to full (free)" (greyed until the vow is answered, as before).
- **Note:** the intro plays once per arrival. Reopening a stop whose screen is already up shows no intro, which is the intended rule.
