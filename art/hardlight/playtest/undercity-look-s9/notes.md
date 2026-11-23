# S9 signs and landmark: notes

State: code and tests written; the captures were NOT obtained (two batch capture runs and one more were closed by the memory sentinel; see the report). No images in this folder.

Placeholders (replace with lore-writer text): hologram plaza slogan "UNITY IS MANDATORY" (SignWords id unity-mandatory, on the plinth in UndercityLandmark.HoloSlogan). Screen words come from the sign font by kind (UndercityLandmark.ScreenWords/WordOf): MARKET 市場, CLINIC 診所, HOSTEL 旅館, BAR 酒吧, NOODLES 麵, REPAIR 修理, NIGHT MKT 夜市, PHARMACY 藥房, GUESTHOUSE 賓館.
Hologram is a fixed plaza landmark at (672, 34..114, 262), built whenever the district is the Undercity; nothing reads the Uplink, the mission or the terminal.
Hook: one line in Runtime/Feel/HlFeel.cs after Dressing.Build (not claimed by another stream).
Holo shader registered in HlShaderRefs (Required + Resources/HlShaderRefs.asset).
S3 note: the shader reads global _HlNightBlend; the hologram colour is State red/white, no pink or cyan.
Plan found 5 street screens (x 440 street) and 0 market screens; the market square (140, 205) found no wall face, open item.
