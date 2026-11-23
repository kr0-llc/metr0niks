# S9 signs and landmark

What changed: a fixed State hologram over the Undercity plaza (672, 34..114, 262; Undercity only, no Uplink logic), five warm megablock ad screens on the x 440 street, three free-standing ad masts at the market square edge (22 m from (140, 205), no wall face matched there; view only, no collision), `Shaders/Holo/HlHolo.shader`.

Captures (day, and `-night` with look night on and rain; `-before` = landmark off; `-view` = camera level so the 80 m figure is in frame): 01, 05, 14, C1, 01-view, 05-view, 14-view, C1-view, podium (inside 60 m, the figure is dimmed to ~7%: only a faint ghost in the sky), podium-far (130 m, full strength, reads as the State worker with a star and the slogan), street440, market. Harness: `Tests/PlayMode/UndercityLandmarkCapture.cs` ([Explicit]).

Seen: the figure reads as a figure (worker, arms up, star, sunburst, plinth text) from C1 and from slum level at level pitch; from the tour's chase cameras (looking down 40 degrees) it is out of frame, so 01/05/14 plain show no figure.

Numbers: the landmark is 2 renderers, 2 materials (figure, screens), 2 draws, no collider. UnityStats draw and triangle counts printed by the harness were stale, so no before/after draws or triangles are claimed.

Placeholders: plinth "UNITY IS MANDATORY" (UndercityLandmark.HoloSlogan, SignWords unity-mandatory); screen words by sign-font kind (WordOf): MARKET 市場, CLINIC 診所, HOSTEL 旅館, BAR 酒吧, NOODLES 麵, REPAIR 修理, NIGHT MKT 夜市, PHARMACY 藥房, GUESTHOUSE 賓館.
Palette: State red/white on the figure; screens sodium amber, orange and warm white (no pink, magenta, cyan).
Open: the sky dome and clouds in every frame are not mine; S3's pools do not read the hologram colour yet.
