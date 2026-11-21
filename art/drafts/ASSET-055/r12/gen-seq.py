# ASSET-055 r12 (r9b per scene: python3 gen-seq.py <scene>): writes game/<scene>/sequence.json. kr0 on r9 (2026-11-21): "I want undercity to be like foundry belt where the character comes down. Otherwise it looks good."
# The r8 Foundry Belt convoy beats (fixed frame, the Breaker falls in, squash, dust, 2.6 px shake) over r9's sharp full-res painting:
# an empty plate (plate.png, the canon with only the Breaker region repainted) until impact, then the canon itself takes over.
import json, sys
S = sys.argv[1]
P = json.load(open('plate.json'))[S]; BR = json.load(open(f'game/{S}/breaker.json'))
r8 = json.load(open(f'../r8/game/{S}/sequence.json')); r9 = json.load(open('../r9/game/underpass/sequence.json'))
seq = {
  'version': 'ASSET-055 r12', 'scene': S, 'canvas': r9['canvas'],
  'files': {'emptyPlate': 'plate.png', 'emptyPlateNote': '2752x1536, the canon panel with the Breaker, jets, dust and chips repainted inside plate-erase-mask.png; every pixel outside the mask is the canon (compose-plate.py)',
            'canon': P['canon'], 'breaker': 'breaker.png', 'dust': 'dust.png', 'poster': 'poster.jpg'},
  'plate': r9['plate'], 'picture': {'bottom': P['pictureBottom'], 'note': r9['picture']['note']}, 'easings': r9['easings'], 'text': r8['text'],
  'breaker': {'png': BR['plate'], 'source': BR['source'], 'footPoint': P['foot'], 'lensPoint': P['lens'],
              'note': 'breaker.png is cut from the canon at full resolution (source px); draw it at png (plate px). It falls and squashes about footPoint'},
  'beats': {
    'background': 'the empty plate and the ambient overlays alone from 0 to fall.start',
    'fall': r8['beats']['fall'], 'contactShadow': r8['beats']['contactShadow'], 'impactSquash': r8['beats']['impactSquash'],
    'dustRing': dict(r8['beats']['dustRing'], note='faint code puffs under the painted dust, as r8'),
    'dustPunch': {'start': 'impact', 'layer': 'dust.png at dust.json (plate px), the canon\'s own painted dust, splash and chips', 'scale': {'about': 'footPoint', 'x': [0.5, 1.0], 'y': [0.6, 1.0], 'dur': 0.2, 'ease': 'outCubic'}, 'alphaIn': 0.06, 'note': 'r8b numbers (kr0: "the cloud of dust when landing is cooler"); it stays at full alpha until the canon takes over'},
    'debris': r8['beats']['debris'], 'lensFlash': r8['beats']['lensFlash'],
    'plateShake': dict(r8['beats']['plateShake'], overscan='zoom 1 + 0.004*k about the plate centre while shaking (k = 1 - q/0.3), back to exactly 1 after'),
    'canonTakeover': {'start': 'impact + 0.55', 'dur': 0.25, 'ease': 'linear', 'note': 'the canon painting fades in over the empty plate, the Breaker and the dust (all three are cut from it, so nothing jumps); from impact + 0.8 s the frame is the canon itself, the end frame equals the canon still'},
  },
  'ambient': {'note': r9['ambient']['note'], 'lamps': P['lamps'], 'signs': P['signs']},
  'variants': {k: {'duration': r8['variants'][k]['duration'], 'note': r8['variants'][k]['note'], 'fall': r8['variants'][k]['fall'],
                   'impact': round(r8['variants'][k]['fall']['start'] + r8['variants'][k]['fall']['dur'], 3), 'timeline': r9['variants'][k]['timeline']} for k in ('review', 'game')},
  'zOrder': ['empty plate (until the takeover)', 'canon (fading in at the takeover)', 'ambient overlays', 'contact shadow', 'dust ring back', 'dust punch', 'breaker (+afterimages, lens flash)', 'dust ring front', 'debris', '--- plate clip ends ---', 'frame', 'op', 'name', 'card1..3', 'job', 'drop'],
}
seq['darkness'] = {'color': 'rgba(8,10,26,0.74)', 'until': 'impact', 'lamps': P['lamps'], 'lampGlow': {'colour': 'rgba(255,170,80,A)', 'radiusScale': 1.6, 'alpha': 0.35}, 'note': 'fill the whole plate with color until impact, with screen glows at the lamps so they stay lit; it cuts away at impact (the white flash covers the cut). kr0 kept the dark reveal (r10).'}
json.dump(seq, open(f'game/{S}/sequence.json', 'w'), indent=1, ensure_ascii=False)
print('ok', {k: v['impact'] for k, v in seq['variants'].items()})
