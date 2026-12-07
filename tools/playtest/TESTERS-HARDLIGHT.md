METR0NIKS: READ ME FIRST
========================

Metr0niks is a co-op mech game. You pilot an 8 m mech through a
locked-down city: splice relays, crack State vaults, hack the Uplink and
get out alive. Play solo, or with a friend online or on the same network.
You can be playing in 5 minutes.


1. START THE GAME (1 minute)
----------------------------
WINDOWS
  Unzip the whole folder anywhere, then run Metr0niks-Hardlight.exe.
  If Windows says "Windows protected your PC": press More info, then Run anyway.

LINUX (x86_64)
  Unzip, then in a terminal in that folder:
    chmod +x Metr0niks-Hardlight.x86_64 && ./Metr0niks-Hardlight.x86_64
  (The itch app does this for you.)

MAC (Apple Silicon and Intel)
  Unzip and open Metr0niks.app. The app is not signed by Apple, so the
  first time macOS blocks it ("can't be opened" or "is damaged"). Fix it once:
    - Right-click Metr0niks.app, choose Open, then Open again.
    - macOS 15 or newer: try to open it once, then go to
      System Settings > Privacy & Security, scroll down, press Open Anyway.
    - Still blocked? In Terminal run (drag the app in for the path):
        xattr -dr com.apple.quarantine /path/to/Metr0niks.app

Easiest updates: install the itch app (itch.io/app) and add Metr0niks there.
It downloads only what changed.


2. FIRST GAME (3 minutes)
-------------------------
  - Title screen: press NEW CAMPAIGN. Your crew calls in (Esc skips a call).
  - On the city map open KREW'S GARAGE (GO TO GARAGE). Pick a frame,
    press EQUIP, then click each Netsight power once. Press TO METR0NIKS.
  - Back on the city map, pick the Undercity and DEPLOY. Its first mission
    teaches the controls as you play.
  - An op is a few missions in a row. Lose one and the op ends.
  - CONTINUE on the title picks up where you left off.

Heads-up: dropping into a mission takes a few seconds (longer on slower
PCs) while the district builds. It has not crashed. Just wait.


3. CONTROLS (mouse and keyboard)
--------------------------------
  WASD ............ walk (camera-relative)
  Mouse ........... aim the torso
  Left mouse ...... light gun (hold)
  Right mouse ..... heavy weapon: when its bar is full, hold, then
                    release as the ring closes. On the ring = Perfect, x2
  Shift ........... dash; hold it to keep running (costs heat)
  Space ........... jump-jet
  E (hold) ........ splice a relay, breach a vault, hack the Uplink,
                    fix a broken droid (tap E sends it to your mech)
  Tab ............. Netsight vision on/off: the mouse looks around,
                    1-3 pick a power, click to cast it
  M ............... Netsight map
  R ............... Trace: shows enemies, cameras and vaults near you
  Q ............... shoulder part, if fitted
  E (hold) ........ at the Uplink after the boss falls: extract
  T ............... switch camera view (Chase is the default)
  Y ............... change the look (Bold comic is the default)
  F2 .............. send kr0 a bug report or a note
  Esc ............. pause / settings      H ..... hide tips
Change any key in SETTINGS.


4. CO-OP WITH A FRIEND
----------------------
  Both players need the same download (get the latest from itch).
  HOST: title > CO-OP > HOST A MISSION. A 6-character ROOM CODE appears.
        Send it to your friend.
  JOIN: title > CO-OP, type the code, press JOIN.
  Both press READY, then the host presses START.
  Same house or office? Use HOST ON LAN / JOIN LAN instead.
  No accounts and no port forwarding. Dropped? REJOIN within 60 seconds.
  "The host runs build X, you have Y": one of you needs the latest download.


5. IF IT STUTTERS OR BREAKS
---------------------------
  Stutter: SETTINGS > DISPLAY: VSync on, Render scale 75% or 50%.
           FPS monitor shows frame times.
  Bug or idea: press F2 (or SETTINGS > DISPLAY > REPORT A BUG), type
       what happened and send it. It reaches kr0 with a screenshot
       and the game's log. Nothing is sent unless you press send.
  Logs (Player.log):
    Windows  %USERPROFILE%\AppData\LocalLow\kr0\Metr0niks\
    Linux    ~/.config/unity3d/kr0/Metr0niks/
    Mac      ~/Library/Logs/kr0/Metr0niks/
