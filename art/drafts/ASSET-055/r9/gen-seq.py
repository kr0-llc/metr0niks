# ASSET-055 r9: writes game/<scene>/sequence.json for the camera-reveal splash.
# No empty plate: every frame is the canon painting (full-res source) seen through a camera (zoom + view centre).
# The UI timeline and the impact timing are r8's game cut (kr0 liked the r8 Foundry Belt convoy game cut: impact at 0.60 s).
# usage: python3 gen-seq.py   (reads plate.json, writes game/underpass/sequence.json)
import json
P = json.load(open('plate.json'))
DISTRICT_JOB = {'UPLINK RAID': 'Clear the waves, get to the Uplink, drop the Juggernaut, hold the zone.'}
SCENES = {
  'underpass': dict(op='OP 1 · FIRST LIGHT · UPLINK RAID', name='UNDERCITY', kind='UPLINK RAID', cards=['Full combo', 'Scrap storm', 'Wave 4 elsewhere'],
                    open=dict(x=0, y=0, z=2.2), drift=dict(x=0, y=0, z=2.28)),
}
def keys(*k, ease='linear'): return {'keys': [list(x) for x in k], 'ease': ease}
def layers(t):
    L = []
    L.append(dict(id='frame', start=t['frame'], dur=0.25, props={'opacity': keys((0, 0), (1, 1), ease='outCubic')}, note='cream frame (26 px paper + 8 px ink border) fades in'))
    L.append(dict(id='op', start=t['op'], dur=0.28, props={'opacity': keys((0, 0), (1, 1), ease='outCubic'), 'x': keys((0, -520), (1, 0), ease='outCubic')}, note='amber op line slides in from the left'))
    L.append(dict(id='name', start=t['name'], dur=0.2, props={'opacity': keys((0, 0), (0.1667, 1), (1, 1)), 'scale': keys((0, 2.4), (1, 1.0), ease='inQuad'), 'rot': keys((0, -2.5), (1, 0), ease='inQuad')},
                  pivot=[0, 0.6], kick={'after': 0.2, 'dur': 0.14, 'ampPx': 7, 'freqRad': 120, 'yFactor': 0.6, 'decay': 'linear'}, note='district name slams in from 2.4x, then a 0.14 s kick'))
    for i, (cid, off) in enumerate(zip(['card1', 'card2', 'card3'], t['cardOffsets'])):
        L.append(dict(id=cid, start=t['cards'] + off, dur=0.24, restRotDeg=[-2, 1.5, -1][i],
                      props={'opacity': keys((0, 0), (0.25, 1), (1, 1)), 'scale': keys((0, 0.6), (0.7, 1.1), (1, 1.0))}, note='sticker pops with overshoot'))
    L.append(dict(id='job', start=t['job'], dur=0.3, props={'opacity': keys((0, 0), (1, 1), ease='outCubic'), 'y': keys((0, 24), (1, 0), ease='outCubic')}, note='one-line job rises in'))
    L.append(dict(id='drop', start=t['job'], dur=0.3, props={'opacity': keys((0, 0), (1, 1), ease='outCubic'), 'y': keys((0, 24), (1, 0), ease='outCubic')}, note='drop button with its skip bar, together with the job line'))
    return L
# move = the camera's tilt down and out; it ends exactly on impact (= r8 fall.start + fall.dur)
VAR = {
  'review': dict(duration=4.5, note='slower cut for review (r8 review pacing)', move=dict(start=0.72, dur=0.30),
                 t=dict(frame=1.75, op=1.8, name=2.15, cards=2.6, cardOffsets=[0, 0.15, 0.30], job=3.1)),
  'game': dict(duration=2.5, note='the build: the splash holds 2.5 s (DropSplash.Hold); any key skips after 1 s (SkipAfter). Impact at 0.60 s, as the r8 game cut kr0 liked; everything is on screen by 2.0 s.',
               move=dict(start=0.40, dur=0.20), t=dict(frame=0.92, op=0.96, name=1.14, cards=1.36, cardOffsets=[0, 0.1, 0.2], job=1.7)),
}
for s, c in SCENES.items():
    p = P[s]
    seq = {
      'version': 'ASSET-055 r9', 'scene': s, 'canvas': {'w': 1920, 'h': 1080, 'fps': 25, 'origin': 'top-left, y down, plate pixels (the 1920x1080 frame of the canon painting)'},
      'files': {'plate': p['canon'], 'plateNote': 'the CANON painting itself, full resolution; never an empty or inpainted plate', 'dust': 'dust.png', 'breaker': 'breaker.png', 'poster': 'poster.jpg'},
      'plate': {'sourceRect': p['sourceRect'], 'sourceSize': p['sourceSize'],
                'note': 'the 1920x1080 plate is sourceRect of the canon image scaled to 1920x1080 (the same frame as the canon v2 still). Import the canon at full resolution (no 2048 cap, no compression that softens it: Max Size 4096, Compression None or High Quality, Filter Bilinear, mip maps on). Plate px = (source px - sourceRect.xy) * 1920 / sourceRect.w.'},
      'picture': {'bottom': p['pictureBottom'], 'note': 'the painting has a dark band under the picture from this y down; impact fx stay above it'},
      'easings': {'linear': 'x', 'outCubic': '1-(1-x)^3', 'inQuad': 'x*x', 'inCubic': 'x^3', 'outBack': '1+2.2(x-1)^3+1.2(x-1)^2', 'note': 'x is the clamped 0..1 progress'},
      'text': {'op': c['op'], 'name': c['name'], 'cards': [
          {'head': 'CONTRACT · SHARED', 'headColor': '#ff4f9a', 'card': 'paper', 'value': c['cards'][0]},
          {'head': 'CONDITION', 'headColor': '#ffb340', 'card': 'dark', 'value': c['cards'][1]},
          {'head': 'TWIST', 'headColor': '#0e8fa6', 'card': 'paper', 'value': c['cards'][2]}],
        'job': DISTRICT_JOB[c['kind']], 'dropButton': 'DROP IN · ' + c['kind'], 'missionKind': c['kind']},
      'breaker': {'png': p['breakerPng'], 'footPoint': p['foot'], 'lensPoint': p['lens'], 'note': 'breaker.png is cut from the same canon painting; draw it only while the dust punch plays (so the punched dust never covers the legs), then it is the painting again'},
      'camera': {
        'model': 'a view of the plate: zoom z about a view centre (cx, cy) in plate px; screen = (plate - c) * z + (960, 540). The view is clamped so it never leaves the plate (cx in [960/z, 1920-960/z], cy in [540/z, 1080-540/z]). In Unity: the plate is a RawImage of the full canon (uvRect = sourceRect) and the camera is its RectTransform scale z and anchoredPosition (960-cx*z, ...) or uvRect, whichever is simpler; UI is not under it.',
        'open': {'view': c['open'], 'note': 'view given as top-left (x, y) in plate px and zoom z: the upper left of the painting (overpass, lamps, rain, the pillar and the water tower), above and left of the Breaker, which is not in view'},
        'hold': {'to': c['drift'], 'ease': 'linear', 'note': 'from 0 to move.start a slow push in, anchored at the same top-left'},
        'move': {'to': {'x': 0, 'y': 0, 'z': 1.045}, 'ease': 'inCubic', 'interp': 'z in log space; the view centre linear in the same eased progress', 'note': 'the tilt down and out: accelerates and slams into the full frame on impact (move.start + move.dur = impact)'},
        'settle': {'dur': 0.45, 'from': 1.045, 'to': 1.0, 'ease': 'outCubic', 'note': 'after impact the zoom settles to exactly 1 about the plate centre: the end frame is the canon frame'},
        'shake': {'dur': 0.32, 'ampPx': [7, 5], 'formula': 'k = 1 - q/0.32; ox = k*7*sin(90q); oy = k*5*cos(77q+1), screen px, added to the view; stays inside the 1.045 overscan', 'affects': 'plate and impact fx, not the UI'},
      },
      'beats': {
        'speedLines': {'during': 'last 60% of move', 'count': 14, 'color': '230,236,255', 'alpha': '0.5 * sin(pi * u)', 'note': 'thin vertical ink-white streaks over the Breaker\'s column, sell the fall while the camera whips down'},
        'flash': {'start': 'impact', 'dur': 0.12, 'color': '255,255,255', 'alpha': '0.4 * (1 - q/0.12)^2', 'blend': 'screen, full plate'},
        'lensFlash': {'start': 'impact', 'dur': 0.4, 'at': 'lensPoint', 'curve': 'f = (1 - q/0.4)^1.5', 'outer': {'radiusPx': 120, 'color': '255,180,220', 'alpha': '0.85 f'}, 'inner': {'radiusPx': 40, 'color': '255,255,255', 'alpha': '0.95 f'}, 'blend': 'screen'},
        'dustPunch': {'start': 'impact', 'layer': 'dust.png at dust.json (plate px)', 'scale': {'about': 'footPoint', 'x': [1.35, 1.0], 'y': [1.6, 1.0], 'dur': 0.28, 'ease': 'outCubic'}, 'alpha': {'in': 0.04, 'holdTo': 0.3, 'fadeTo': 0.55, 'note': '0 to 1 in 0.04 s, 1 until 0.30 s, then fades to 0 by 0.55 s: the painting underneath already has the dust, so it ends as painted'},
                      'note': 'the canon\'s own painted dust cloud, splash and chips cut as a layer: it punches out from the feet bigger than painted and shrinks back onto the painting'},
        'debris': {'chips': 22, 'life': 0.8, 'waterStreaks': 10, 'note': 'r8 chips and water streaks, gone by 0.8 s'},
      },
      'ambient': {'note': 'light overlays drawn over the sharp painting, under the camera: rain streaks (screen space), lamp breathing and flicker (screen blend glows at lamp points), sign flicker (pink and cyan), far headlights on the back deck, rain splashes on the street. Never a video of the plate.',
                  'lamps': p['lamps'], 'signs': p['signs']},
      'variants': {k: {'duration': v['duration'], 'note': v['note'], 'move': v['move'], 'impact': round(v['move']['start'] + v['move']['dur'], 3), 'timeline': layers(v['t'])} for k, v in VAR.items()},
      'zOrder': ['plate (canon, camera)', 'ambient overlays', 'breaker.png + dust punch (impact only)', 'debris', 'speed lines', 'flash, lens flash', '--- camera ends ---', 'frame', 'op', 'name', 'card1..3', 'job', 'drop'],
    }
    json.dump(seq, open(f'game/{s}/sequence.json', 'w'), indent=1, ensure_ascii=False)
print('ok')
