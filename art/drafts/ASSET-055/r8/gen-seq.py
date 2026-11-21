# ASSET-055 r8: writes game/<scene>/sequence.json (the one source of beats, easings and values the animatics and the Unity build both follow).
import json
B = json.load(open('plates/breaker.json'))
PICTURE_BOTTOM = {'underpass': 950, 'smelter-row': 955, 'freight-yard': 946}   # the r4 plates carry a baked dark band under the picture; fx stop above it
LENS = {'underpass': [1112, 511], 'smelter-row': [1262, 521], 'freight-yard': [1152, 627]}
DISTRICT_JOB = {
  'UPLINK RAID': 'Clear the waves, get to the Uplink, drop the Juggernaut, hold the zone.',   # existing r7 line (TipText.BriefingZone says "the boss" in code)
  'CONVOY': 'Escort the truck to the end: it moves only while you stay close.',               # GDD Convoy: escort, truck moves only while a pilot is within 12 m, a destroyed truck loses the mission
  'SABOTAGE': 'Plant the charges at the guarded sites across the district.',                  # GDD Sabotage: plant explosive charges at several guarded sites; HUD PLANT THE CHARGES
}
SCENES = {
  'underpass':    dict(op='OP 1 · FIRST LIGHT · UPLINK RAID', name='UNDERCITY', kind='UPLINK RAID', cards=['Full combo', 'Scrap storm', 'Wave 4 elsewhere']),
  'smelter-row':  dict(op='OP 2 · CONVOY', name='FOUNDRY BELT', kind='CONVOY', cards=['Wrecking crew', 'Heat wave', 'Deeper insertion']),
  'freight-yard': dict(op='OP 2 · SABOTAGE', name='FOUNDRY BELT', kind='SABOTAGE', cards=['Full combo', 'Reinforced', 'Elite on wave 4']),
}
def tw(**p): return p
def keys(*k, ease='linear'): return {'keys': [list(x) for x in k], 'ease': ease}
def layers(t):
    L = []
    L.append(dict(id='frame', start=t['frame'], dur=0.25, props={'opacity': keys((0, 0), (1, 1), ease='outCubic')}, note='cream frame (26 px paper + 8 px ink border) fades in; nothing but the plate shows before it'))
    L.append(dict(id='op', start=t['op'], dur=0.28, props={'opacity': keys((0, 0), (1, 1), ease='outCubic'), 'x': keys((0, -520), (1, 0), ease='outCubic')}, note='amber op line slides in from the left'))
    L.append(dict(id='name', start=t['name'], dur=0.2, props={'opacity': keys((0, 0), (0.1667, 1), (1, 1)), 'scale': keys((0, 2.4), (1, 1.0), ease='inQuad'), 'rot': keys((0, -2.5), (1, 0), ease='inQuad')},
                  pivot=[0, 0.6], kick={'after': 0.2, 'dur': 0.14, 'ampPx': 7, 'freqRad': 120, 'yFactor': 0.6, 'decay': 'linear'}, note='district name slams in from 2.4x, then a 0.14 s kick'))
    for i, (cid, off) in enumerate(zip(['card1', 'card2', 'card3'], t['cardOffsets'])):
        L.append(dict(id=cid, start=t['cards'] + off, dur=0.24, restRotDeg=[-2, 1.5, -1][i],
                      props={'opacity': keys((0, 0), (0.25, 1), (1, 1)), 'scale': keys((0, 0.6), (0.7, 1.1), (1, 1.0))}, note='sticker pops with overshoot'))
    L.append(dict(id='job', start=t['job'], dur=0.3, props={'opacity': keys((0, 0), (1, 1), ease='outCubic'), 'y': keys((0, 24), (1, 0), ease='outCubic')}, note='one-line job rises in'))
    L.append(dict(id='drop', start=t['job'], dur=0.3, props={'opacity': keys((0, 0), (1, 1), ease='outCubic'), 'y': keys((0, 24), (1, 0), ease='outCubic')}, note='drop button with its skip bar, together with the job line'))
    return L
VAR = {
  'review': dict(duration=4.5, note='the review animatic kr0 marked (r7 pacing)', fall=dict(start=0.8, dur=0.22),
                 t=dict(frame=1.75, op=1.8, name=2.15, cards=2.6, cardOffsets=[0, 0.15, 0.30], job=3.1)),
  'game': dict(duration=2.5, note='the build: the splash holds 2.5 s (DropSplash.Hold); any key skips after 1 s (SkipAfter). Everything is on screen by 1.95 s.', fall=dict(start=0.45, dur=0.15),
               t=dict(frame=0.92, op=0.96, name=1.14, cards=1.36, cardOffsets=[0, 0.1, 0.2], job=1.7)),
}
for s, c in SCENES.items():
    b = B[s]
    seq = {
      'version': 'ASSET-055 r8', 'scene': s, 'canvas': {'w': 1920, 'h': 1080, 'fps': 25, 'origin': 'top-left, y down, plate pixels'},
      'files': {'background': 'background.jpg', 'breaker': 'breaker.png', 'ambient': 'ambient.mp4', 'poster': 'poster.jpg'},
      'easings': {'linear': 'x', 'outCubic': '1-(1-x)^3', 'inQuad': 'x*x', 'note': 'x is the clamped 0..1 progress of a tween or of a keyframe segment'},
      'text': {'op': c['op'], 'name': c['name'], 'cards': [
          {'head': 'CONTRACT · SHARED', 'headColor': '#ff4f9a', 'card': 'paper', 'value': c['cards'][0]},
          {'head': 'CONDITION', 'headColor': '#ffb340', 'card': 'dark', 'value': c['cards'][1]},
          {'head': 'TWIST', 'headColor': '#0e8fa6', 'card': 'paper', 'value': c['cards'][2]}],
        'job': DISTRICT_JOB[c['kind']], 'dropButton': 'DROP IN · ' + c['kind'], 'missionKind': c['kind']},
      'breaker': {'png': {'x': b['x'], 'y': b['y'], 'w': b['w'], 'h': b['h']}, 'footPoint': [b['footX'], b['footY']], 'lensPoint': LENS[s], 'anchor': 'scale and fall about footPoint (squash keeps the feet on the ground)'},
      'ambient': {'loopSeconds': 8, 'note': 'ambient.mp4 is the empty plate plus rain, steam, smoke, lamp and sign flicker, 8 s seamless loop at 25 fps. Play it looping from t = 0 under everything; it never stops while the splash shows (also through the impact shake).'},
      'plate': {'scale': 1.015, 'about': [960, 540], 'why': 'covers the 2 to 3 px shake so the dark ink behind never shows at the plate edge'},
      'clip': {'rect': [0, 0, 1920, PICTURE_BOTTOM[s]], 'why': 'the plate image has a dark band baked under the picture (from y = rect bottom); dust, debris, shadow and the Breaker are masked to this rect (RectMask2D) so nothing draws on the dark band, with or without the cream frame'},
      'beats': {
        'background': 'plate + ambient alone from 0 to fall.start',
        'fall': {'ease': 'inQuad', 'dy': ['-(footY+60)', 0], 'formula': 'dy = -(footY+60) * (1 - s*s), s = (t-start)/dur clamped', 'stretch': {'sx': 0.96, 'sy': 1.06}, 'afterimages': {'count': 3, 'stepPx': 26, 'alpha': '0.14*(4-k)/3 for k = 3,2,1', 'note': 'same sprite drawn k*26 px higher'}},
        'contactShadow': {'color': '8,10,22', 'rx': '170 * (0.5+0.5*s) while falling, 170 after', 'ry': 22, 'alpha': '0.55*s*s while falling, 0.42 after', 'at': 'footPoint.y - 6'},
        'impactSquash': {'about': 'footPoint', 'phase1': {'dur': 0.07, 'ease': 'linear', 'sx': [1, 1.07], 'sy': [1, 0.88]}, 'phase2': 'damped spring, k seconds after phase 1: w = exp(-7k)*cos(22k); sx = 1 + 0.07w; sy = 1 - 0.12w; settled by about 0.6 s'},
        'dustRing': {'start': 'impact', 'dur': 1.0, 'puffs': 18, 'color': '214,196,168', 'ellipseSquashY': 0.16, 'radiusPx': {'from': 70, 'to': 630, 'ease': 'outCubic', 'progress': 'min(1, q*1.4)'}, 'puffSizePx': '36 + 70*e*(0.7..1.2)', 'alpha': '0.5*(1-q)*(1-0.4q), q = 0..1 over dur', 'risePx': 'up to 50 * q', 'order': 'back half (sin<0) drawn behind the Breaker, front half in front', 'clipped': True},
        'debris': {'chips': 26, 'life': 0.9, 'colors': ['rgb(48,44,58)', 'ink'], 'waterStreaks': 10, 'gravityPxS2': 3000},
        'plateShake': {'start': 'impact', 'dur': 0.3, 'ampPx': [2.6, 2.2], 'formula': 'k = 1 - q/0.3; ox = k*2.6*sin(90q); oy = k*2.2*cos(77q+1)', 'affects': 'plate, ambient, Breaker and fx; not the UI'},
        'lensFlash': {'start': 'impact', 'dur': 0.4, 'blend': 'screen', 'at': 'lensPoint, inside the Breaker transform', 'curve': 'f = max(0, 1 - q/0.4)^1.5', 'outer': {'radiusPx': 110, 'color': '255,180,220', 'alpha': '0.85*f'}, 'inner': {'radiusPx': 38, 'color': '255,255,255', 'alpha': '0.95*f'}, 'idleGlow': {'radiusPx': 34, 'color': '#ff4f9a', 'alpha': '0.05+0.04*sin(2pi t/4)', 'whileFalling': 0.1}},
      },
      'variants': {k: {'duration': v['duration'], 'note': v['note'], 'fall': v['fall'], 'timeline': layers(v['t'])} for k, v in VAR.items()},
      'zOrder': ['plate', 'ambient (video)', 'contactShadow', 'dustRing back', 'breaker (+afterimages, lens flash)', 'dustRing front', 'debris', '--- plate rect clip ends ---', 'frame', 'op', 'name', 'card1..3', 'job', 'drop'],
    }
    json.dump(seq, open(f'game/{s}/sequence.json', 'w'), indent=1, ensure_ascii=False)
print('ok')
