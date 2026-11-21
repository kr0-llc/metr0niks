# ASSET-055 r10: the "dark reveal" beat (kr0 2026-11-21): the frame is night until impact, then the darkness cuts away with the flash.
# adds `darkness` to game/underpass/sequence.json; lamps and signs come from the r9 package (same 1920x1080 plate).
import json
r9 = json.load(open('../r9/game/underpass/sequence.json'))['ambient']
p = 'game/underpass/sequence.json'; d = json.load(open(p))
d['version'] = 'ASSET-055 r10'
d['darkness'] = {'color': 'rgba(8,10,26,0.74)', 'until': 'impact', 'lamps': r9['lamps'], 'signs': r9['signs'],
                 'lampGlow': {'colour': 'rgba(255,170,80,A)', 'radiusScale': 1.6, 'alpha': 0.35}, 'signGlow': {'radiusPx': 70, 'alpha': 0.35},
                 'note': 'fill the whole plate with color until the impact time of the variant, with screen glows at the lamps and signs so they stay lit; it cuts away at impact (the white flash covers the cut)'}
json.dump(d, open(p, 'w'), indent=1)
