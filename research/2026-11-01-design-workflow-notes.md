# Design workflow notes: the six-concepts round

2026-11-01 · for kr0 · what worked and what didn't in how the [six concepts](../design/concepts/README.md) were made, so the next round goes better. Limitations first, as kr0 asked.

## How this round ran

One thread, about half an hour of work. Read BOARD.md and the GDD sections that mattered; posted the plan on the board (architect); asked kr0 four questions with a stated default for each, and kept working; wrote six concepts to one fixed outline; generated one key art image per concept in parallel with Scenario; ran a cold reviewer pass (a separate Claude agent with the reviewer brief); folded in kr0's answers and the review; wrote this note and a backlog. Small commits, pushed to main.

## Limitations

1. **No Unity in the loop.** The thread runs in a cloud container with no Unity Editor, so no concept was greyboxed, rendered or played. The Editor is on kr0's PC and is reachable only through a Remote Control session, which this round didn't use. Every rendering claim is from Claude's knowledge, not a test on Unity 6.6.
2. **Rendering claims need checking.** The reviewer caught real mistakes: Rendering Layers named where camera culling masks were meant, baked lighting on things that get destroyed, a stacked overlay camera doing refraction it can't do, a "URP 6.6" that isn't a version. Without a spike, the next round will make different mistakes of the same kind.
3. **The reviewer is the same model family as the writer.** Its read was useful and cold (it didn't see the drafting), but it shares the writer's blind spots. It can't replace kr0 or a playtest.
4. **The brief's key word was ambiguous.** "Hackers" read as a mechanic; kr0 meant the look. The first draft built hacking into every concept, and the answer arrived after the drafts were written, so they had to be reworked. A one-line question before drafting would have saved that.
5. **The GDD answers "what are the rules", not "who is this for".** Target audience, player fantasy and what makes it fun are TBD in the GDD, so the concepts had no stated audience to aim at. Concepts ended up judged against the pillars, which kr0 then said aren't sacred.
6. **Estimates are guesses.** Art cost, code risk and slice lengths are Claude's judgement with nothing measured behind them. The reviewer called two of them optimistic, and they were raised.
7. **Text-only concepts are hard to judge for a visual game.** The key art helps, but an image model's picture says nothing about how the camera feels in motion, which is what a camera concept is about.
8. **The image model ignores "no text".** Every key art image has made-up signage, and one mech has an invented crew name painted on it. Fine for mood, misleading if anyone reads them as names.
9. **The agent pattern fits code, not ideas.** There is no implementer or verifier step for a concept round. The architect plan and reviewer pass carried over; the rest didn't.
10. **Branch friction.** The session was given a feature branch while CLAUDE.md says push straight to main. The work was pushed to both.
11. **Connectors.** Figma failed to connect in this session, so no mood boards or layouts there. Scenario worked.
12. **One voice.** Six concepts by one author share a structure and a tone. The fixed outline makes them comparable and also makes them sound alike.

## What worked

1. **Ask with defaults, keep moving.** Asking four questions with a stated assumption for each meant nothing waited on kr0, and kr0 only had to correct the wrong guesses. All four answers corrected something (hacking as look, a story solo mode, no gamepad, no sacred rules), and none of them blocked work.
2. **One outline for all six.** Same headings in the same order (pitch, camera, fantasy, loop, hacking, solo, co-op, building, city, enemies, rendering, art, story hooks, pillars, risks, slice) made the comparison table easy to fill and easy to read.
3. **The pillars as a yardstick.** Even though none is sacred, a "what each pillar became" table shows at a glance how far each concept moves from the GDD.
4. **Placeholders and [Story] tags.** A small table of placeholder names and a tag on every story slot keep the story thread from blocking design, and show exactly where kr0's story plugs in.
5. **A cold reviewer pass.** Handing the files, not the reasoning, to a separate reviewer found 30-odd concrete problems, including real rendering errors and contradictions (turns in a game with no turns, "Kept" marked where a rule was dropped).
6. **Parallel key art.** Six images for about 72 Scenario credits and under a minute of wall time, all phone-viewable, with prompts recorded in `art/concepts/prompts.md` so they can be rerun or varied.
7. **Alternatives inside each concept.** Adding "if hacking is only the look" to each concept answered kr0's "show me alternatives" without writing six more concepts.

## Try next time

1. **Ask the one ambiguous word first.** Before drafting, list the brief's key words and ask about the one that could change everything (here, "hackers").
2. **Fill the GDD's TBDs first, or per concept.** Give each concept a one-line audience and player fantasy, so kr0 can judge them on who they're for.
3. **Art before prose.** Generate the key art first and write to the picture kr0 likes; it is cheaper than prose and phone-friendly.
4. **Motion previews.** Use Remote Control on kr0's PC to build a camera greybox per concept and record a 20-second clip with Unity Recorder, so kr0 can feel the camera on a phone.
5. **A rendering check-list.** Keep a short "URP 17.6 can and can't" list in `research/` (from the spike, backlog item 4) and have the reviewer check claims against it.
6. **Two reviewers with different briefs.** One for rules and fun, one for rendering and tech, possibly on different models, to reduce shared blind spots.
7. **A concept template** in `design/` (backlog item 19), so the outline isn't reinvented.
8. **Time-box and size.** Six concepts at about 90 lines each was the right size to skim on a phone; longer would bury the camera, which is the point.
