# Desk fixes quick look (2026-12-01)

Branch `claude/project-thread-103j1m` (protocol 123) in the Editor (Unity 6.6, Mono), `liberation 1` on the Undercity, god and freeze on, Top-down camera.

| Check | Result | Shot |
| --- | --- | --- |
| Six hazard props (U1, U4 gas cages; U2 hanging sign; U5 billboard; U3, U6 transformers) have 3D models at their trigger | **No.** No hazard has its own prop mesh: each trigger draws only its marker (a 3.2 m amber edge box and a diamond, `hazard N/trigger marker`), and only within the marker range. Near U1 the lit amber box reads as a prop; U5 and U6 read as an outline box. The district voxel chunks carry no sign, billboard, cage or transformer at U2 to U5. Props are still the open "hazard clarity" proposal on BOARD. | `haz-U1.png`, `haz-U5.png`, `haz-U6.png` |
| Floor zone gone until tripped | Yes: no footprint at any armed hazard | all `haz-*` |
| 4 minigun rounds trip one | Yes: U6 under held fire reached Hit 4, then Tell, then Live; the marker goes dark once spent | `haz-U6-live.png` |
| Garage TO METR0NIKS held reason during the opening | Yes at 16:9 and 21:9: "Open POWERS and equip your Netsight powers first." on its dark plate over the button (`DropNoteShown` true). Before EQUIP, "Pick a frame and press EQUIP first." shows over EQUIP but Spooky J's card covers its start while it is up. | `garage-16x9.png`, `garage-held-16x9.png`, `garage-held-21x9.png` |
| Seen in passing | At 21:9 the garage mech's minigun arm is cut off by a dark block (render-texture or bay-plate crop); not fixed here | `garage-held-21x9.png` |
