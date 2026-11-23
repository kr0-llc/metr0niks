# GDD fold: GDD-D177 a torn poster stays collected

gdd-keeper, mode fold, 2026-11-22. kr0's web report I3 (20261118204053-da474f19), built on main ef002c03 (collection at the tear, owed bonus) and 96a0a925 (ADDED TO COLLECTION card); mortar splash tears boards ca1637db. Nothing tagged: all of it plays on main.

## What changed

- `design/gdd.md`
  - Garage, Collection, Posters: the cut joins the collection at the tear, an ADDED TO COLLECTION card shows it, and it stays through a death, a lost mission or a quit (replaces "joins when the mission is banked; a death or a downed pilot banks nothing and loses it").
  - Economy, Dao pays for propaganda: the 9 bonus still banks only on an extract, at the Sweep share (60%) for a Sweep, a replayed step or a mission outside the pilot's own op step; a cut collected in a lost mission keeps its 9 owed until an extract on which the pilot tears it again. "One hit from any weapon or heavy, a mortar shell's splash included".
  - Economy: removed the separate **New posters** paragraph, which restated the same bonus rule (duplicate); its one extra fact (the third Sweep-share case and 60%) moved into Dao pays for propaganda.
- `decisions/gdd-decisions.md`: new row GDD-D177, Accepted per kr0's own web report, built main ef002c03, folded.

## Lint of what was touched

- Fixed `duplicate`: Economy had the new-poster bonus in two paragraphs.
- Checked: Op rules "Kept: ... the collection", Mission report NEW line, Glossary Collection and Torn, Crackdown torn-board noise: none contradict.

## For kr0

- The owed 9 pays only on an extract where the pilot tears that cut again (the code: an extract pays owed cuts it carries). If kr0 meant "the next extract pays any owed bonus", that is a small code change. Question: "A poster collected in a lost raid: should its 9 scrap bonus pay on your next extract whatever you tear, or only when you tear that poster again (as built)?"
