# Hardlight Raid art boards

2026-11-01 · for kr0 · mood boards for [the chosen direction](../../design/concepts/hardlight-netsight.md). Not canon. Review page: [index.html](index.html), phone copy: https://claude.ai/artifact/JLHnbCQMRkqpTyNXHWFyuP

Six boards (garage, level, gameplay, Netsight map, enemies, players) in three looks (neon noir, ink, painterly cel), made with Scenario's Gemini 3.1 at 16:9 and 1K, about 12 to 13 CU each (about 240 CU in all). Prompts are in [prompts.json](prompts.json): each prompt is the look's text followed by the board's text. The ink look used two reference images from the ink prototype, `art/ink/canon/mechs.png` and `art/ink/canon/battle.png`.

| File | Scenario asset |
| --- | --- |
| neon-garage / level / gameplay / netsight / enemies / players | NZPgbxttqvZe44XdBdhLgS1p, ED5eeSMgZGkocGbQQrwdPZk5, rE9enFXN79HAANao4jNt48Ta, DhTMpEiujXAbcaEeT28aMjwr, nxcs6PHAtbA1kpttqwJiUUrJ, wpueJrn22Mfjn2HmvTe22Z8C |
| ink-garage / level / gameplay / netsight / enemies / players | H2aoyLLTLBS2WzqMohsgJBNK, hWKz411C9ik7RPzwSwfkSGqp, u5Rs7EAx6z1SKSAWn6Ks4E1u, Dx1xgP4fTBdF5Ubx5UGLthbx, 8ZFp6wfWjAU3qTAgswPvx7QA, 1Niw5veQ8HnFHfuUKdar1vE4 |
| ink-players-b (a second ink run, closer to the original cream paper) | sTXDF8fsfncJZzjUMVGzGYUb |
| cel-garage / level / gameplay / netsight / enemies / players | j6PeGXrGYqpXomFpdifTRb8V, Mwft3BBvs3Ga8WDoPA7GDrGU, gd9mCdsT7uMXgqFVrNurShE5, dZPCqbouNUsLW7sxJQ6HPYdP, WEyN7hYnqoouLYmjuyYr4wPm, B88aZjGvJ3GvGyDpTiBANJFa |

**Process note:** the team plan runs at most 7 Scenario jobs at once. Calls past that fail with a 429. When the failed calls were resent, job results were easy to mismatch with their prompts, and one board was generated twice while another was skipped. Next time, send batches of 7 and record each job id against its file name before waiting.
