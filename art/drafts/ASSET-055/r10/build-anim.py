# ASSET-055 r10: builds anim.html = the r4 ambient layers (loop.html, Breaker mask copy-back removed) + the staged drop-in sequence.
import re
s = open('../r4/loop.html').read()
head, body = s.split('<script src="loopkit.js"></script>')
script = body.split('<script>')[1].split('</script>')[0]
i = script.index('function renderAt(t) {')
amb = script[:i]

tail = script[i:]
ambient = tail[:tail.index('window.renderAt')]
ambient = ambient.replace('g.setTransform(1, 0, 0, 1, 0, 0); g.globalCompositeOperation', 'g.setTransform(...BASE); g.globalCompositeOperation', 1).replace('function renderAt(t) {', 'function ambientAt(t) {').replace('g.drawImage(img.plate, 0, 0, W, H);', 'g.drawImage(img.empty, 0, 0, W, H);', 1)
j = ambient.index('  // keep the Breaker exactly as painted')
ambient = ambient[:j] + '}\n'
amb = amb.replace("const img = {}; let maskPath;", "const img = {};")
new = 'let BASE = [1, 0, 0, 1, 0, 0];\n' + open('seq.js').read()
out = '''<!doctype html>
<html lang="en"><head><meta charset="utf-8"><title>ASSET-055 r10 drop splash sequence (draft, not canon)</title>
<style>
@font-face{font-family:Bangers;src:url("/unity/Assets/Hardlight/Resources/Fonts/Bangers-Regular.ttf")}
@font-face{font-family:Hand;src:url("/unity/Assets/Hardlight/Resources/Fonts/PatrickHandSC-Regular.ttf")}
:root{--paper:#fbf6ea;--ink:#17151f;--dark:#2c2a3e;--pink:#ff4f9a;--cyan:#38e1ff;--amber:#ffb340}
html,body{margin:0;background:#000}
#stage{position:relative;width:1920px;height:1080px;overflow:hidden;font-family:Hand,sans-serif;color:var(--ink)}
canvas{position:absolute;left:0;top:0;width:1920px;height:1080px}
.x{position:absolute;box-sizing:border-box;will-change:transform}
.dp{font-family:Bangers,Impact,sans-serif;letter-spacing:.04em}
.out{color:#fff;-webkit-text-stroke:3px var(--ink);paint-order:stroke fill;text-shadow:5px 5px 0 var(--ink)}
.pk{color:var(--pink)}.am{color:var(--amber)}.cy{color:#0e8fa6}.pa{color:var(--paper)}
.pp{background:var(--paper);border:5px solid var(--ink);border-radius:10px;box-shadow:8px 8px 0 rgba(0,0,0,.35)}
.pd{background:var(--dark);border:4px solid var(--ink);color:var(--paper);border-radius:8px;box-shadow:8px 8px 0 rgba(0,0,0,.35)}
</style></head><body>
<div id="stage"><canvas id="c" width="1920" height="1080"></canvas><div id="ui"></div></div>
<script src="../r4/loopkit.js"></script>
<script>
''' + amb + ambient + new + '''
</script></body></html>
'''
out = out.replace("load('breaker', `game/${scene}/breaker.png`)]", "load('breaker', `game/${scene}/breaker.png`), load('dust', `game/${scene}/dust.png`).catch(() => {}), fetch(`game/${scene}/dust.json`).then(r => r.json()).then(j => { window.DUSTBOX = j; }).catch(() => {}), load('rest', `game/${scene}/rest.png`).catch(() => {}), fetch(`game/${scene}/rest.json`).then(r => r.json()).then(j => { window.RESTBOX = j; }).catch(() => {})]")
open('anim.html', 'w').write(out)
