#!/usr/bin/env python3
"""Builds /metr0niks/about/*.html from landing/src (fragments, site.css, site.js). Run from landing/: python3 build_about.py"""
import re,json,html,os,shutil
R=os.path.dirname(os.path.abspath(__file__));A=R+'/metr0niks/about';AS='/metr0niks/assets/'
IMG=AS+'making/'
def frag(n): return open(f'{R}/src/{n}.frag',encoding='utf8').read()
def split(raw):
    """raw: inner html of one old chapter -> (stamp,h2,lede,[(h3,html)] , pre)"""
    stamp=re.search(r'<div class="stamp">(.*?)</div>',raw);raw=re.sub(r'<div class="stamp">.*?</div>','',raw,1)
    h2=re.search(r'<h2>(.*?)</h2>',raw).group(1);raw=re.sub(r'<h2>.*?</h2>','',raw,1)
    parts=re.split(r'(<h3>.*?</h3>)',raw)
    pre=parts[0];subs=[]
    for i in range(1,len(parts),2): subs.append((re.sub('<.*?>','',parts[i]),parts[i+1]))
    return (stamp.group(1) if stamp else ''),h2,pre,subs
def slug(s): return re.sub(r'[^a-z0-9]+','-',s.lower()).strip('-')
def figs(items): return '<div class="gal g3">'+''.join(f'<figure><button type="button" class="zoom" data-src="{IMG}{f}.webp" aria-label="Enlarge: {c}"><img src="{IMG}{f}.webp" loading="lazy" alt="{c}"></button><figcaption>{c}</figcaption></figure>' for f,c in items)+'</div>'
ART=[]
STAMPS={'early-prototypes':'Oct 23 to Nov 8','hardlight':'Nov 1 to now','cast':'The cast','bosses':'Nov 2026','look':'Nov 2026','propaganda':'The world','sailout':'Nov 29 to now'}
def art(id,t,d,img,lede,secs,stat=None,extra_js=False,navt=None,stamp=''):
    ART.append(dict(id=id,t=t,d=d,img=img,lede=lede,secs=secs,stat=stat,js=extra_js,stamp=STAMPS.get(id,'')))
# 01 game
def card(n,t,d): return f'<div class="lcard"><span class="ln">{n}</span><h3>{t}</h3><p>{d}</p></div>'
WHATIS='<p class="slug">Tear down the State one district at a time in a scrap-built mech, with a friend or on your own.</p><p class="lede">Metr0niks is a fast co-op mech brawler set in a megacity that covers the whole world. Bolt a mech together from salvaged parts in the Krew garage, pick a district on the city map and take it in an <b>op</b>: a run of missions that ends at the district\'s Uplink. Drive and shoot in real time, land your heavy weapon on the beat, hack the grid with Netsight, take down the boss that answers the alarm and extract, because scrap only counts if you get out.</p>'
LOOP=''.join([card('1','Build','In the Krew garage you bolt a mech together from salvaged parts. Every part is a tradeoff between power, armour, speed and heat.'),
 card('2','Pick a district','The city map shows the districts in story order. Choose an op: the Undercity first, then the Foundry Belt, with more to come.'),
 card('3','Run the missions','Each op is a fixed route of missions: hold a zone, escort a truck, plant charges, raid the Uplink. Real-time driving and shooting, solo or with a friend.'),
 card('4','Take a ? stop','Between missions the route stops at a Chapel, a Night Bazaar or a Defector. One choice a visit: a vow, a weapon, a deal, or walk on.'),
 card('5','Take the Uplink','Splice the relays, hack the Uplink and the State answers with a boss. Beat it, hold the ground and extract. Lose a mission and the op restarts, but your garage stays.')])
def chip(t,q=False,d=0): return f'<span class="rchip{" q" if q else ""}" style="animation-delay:{d:.1f}s">{t}</span>'
def route(name,steps,live=True):
    out='';d=0
    for s in steps:
        out+=chip(s,s=='?',d);d+=1.1
    return f'<div class="rt{"" if live else " soon"}"><span class="rn">{name}</span><div class="rc">{out}</div>'+('' if live else '<span class="rs">coming</span>')+'</div>'
MAP='<div class="routes" aria-label="Op routes">'+route('Op 1 · Undercity',['Liberation','?','Uplink'])+route('Op 2 · Foundry Belt',['Convoy','?','Sabotage','?','Uplink'])+route('Op 3 · Ministry Core',['Sabotage','?','Convoy','?','Sabotage','Uplink'],False)+route('Op 4 · Glass Quarter',['Sabotage','?','Convoy','?','Uplink'],False)+'</div>'+figs([('ui-map','The campaign map: districts joined by the Krew route'),('ui-splash','Drop splash')])
MISSIONS='<div class="loop fun">'+''.join([card('Liberation','Hold the zone','Hold a block of the district through five waves.'),card('Uplink raid','Hack and hold','Splice the relays, hack the Uplink, then hold the zone and kill the boss.'),card('Convoy','Escort the truck','The truck only moves while you are near it. Lose it and you lose the mission.'),card('Sabotage','Blow the sites','Plant charges at guarded sites before the State pins you down.')])+'</div>'
FUN=''.join([card('◆','Rhythmic hit mechanics','Your heavy weapon charges on its own and rewards a release on the beat.'),
 card('◆','Netsight','Hack the grid and turn the State\'s own defences against it, with your hacker in your ear.'),
 card('◆','Mech customization from scavenged parts','A bigger gun makes you slower and hotter. Upgrades sharpen a weapon, never add raw stats.'),
 card('◆','Exciting boss battles','The Juggernaut and the Warden each have a body to read: strip the riders, break the legs, wait for the core.'),
 card('◆','Better together','Everything works solo. In co-op you add Tandem Perfects and a shield partner while the other flanks.')])
WORLD='<p class="lede">Metr0niks is a city that covers the planet, with almost no wilderness left. It is run by <b>The State</b> and its open cronies, the megacorps, whose riot drones, police walkers and rooftop snipers keep every district in line. Their Uplinks, lit comms towers on the skyline, tie it all to one grid.</p><p class="lede">You are <b>the Krew</b>: libertarians from the favelas and the underbelly who scrap mechs together out of what the city throws away. Dao runs the garage, Dz33 hacks, Spooky J turns the wrenches, and you pilot. Take the city one district at a time, from the Undercity to the Foundry Belt and beyond.</p>'
TLDR='<div class="tldr"><b>TL;DR</b><p>A fast, arcade co-op mech brawler on a city map. Build a scrap mech in the garage, take a district\'s op mission by mission, beat the boss at its Uplink and get out with the scrap. Lose a mission and the op restarts, but your garage stays.</p><p><a class="btn" href="https://kr0nies.itch.io/metr0niks">Get it on itch.io</a> <a class="btn ghost" href="https://metr0niks.web.app/">Try the browser version</a></p></div>'
art('game','The game','What Metr0niks is, in a minute.','c4','A fast co-op mech brawler: build a scrap mech, take the city district by district.',[
 ('The look','',figs([('c1','Hardlight Raid'),('c4','Netsight turns the city into a grid'),('c5','Red-line transit')])),
 ('What it is','',WHATIS+figs([('mc-garage','The Krew garage at night')])),
 ('How a run plays','','<div class="loop">'+LOOP+'</div>'+figs([('c2','Twin seat'),('c3','Skyline cut')])),
 ('The city map','','<p class="lede">The campaign is a map of the city. Each district is an op: a fixed route of missions and ? stops that ends at its Uplink. Only the first two ops are playable today.</p>'+MAP),
 ('Four kinds of mission','',MISSIONS),
 ("What's fun",'','<div class="loop fun">'+FUN+'</div>'),
 ('A taste of the world','',WORLD),
 ('TL;DR','',TLDR)])
# 02 early prototypes
secs=[]
for k in ['old','ideas','voxel','ink','labs']:
    st,h2,pre,subs=split(frag(k));secs.append((h2,st,pre+''.join(f'<h3>{a}</h3>{b}' for a,b in subs)))
def _f(items,cls='g3'):
    return f'<div class="gal {cls}">'+''.join(f'<figure><button type="button" class="zoom" data-src="{IMG}{f}.webp" aria-label="Enlarge: {c}"><img src="{IMG}{f}.webp" loading="lazy" alt="{c}"></button><figcaption>{c}</figcaption></figure>' for f,c in items)+'</div>'
INK2D=('The ink cut-out prototype','Oct 23 to Oct 26','<p class="lede">The first thing we could actually play: a top-down desert scrapyard drawn as 2D cut-out puppets, with a garage, waves of scuttlers and buildings you could bring down on them. It already had the loop: build a mech, drop in, smash what comes, bring scrap home.</p>'+_f([('e-ink-garage','The garage'),('e-ink-battle','A wave arrives'),('e-ink-collapse','Bringing a building down'),('e-ink-swarm','The swarm'),('e-ink-bursts','Comic-book bursts')]))
ZONES=('Five zones','Oct 26','<p class="lede">The map grew into five zones, each with its own landmark: an underpass plaza, a freight yard with a crane, a smelter row, a glass quarter with a billboard and a terminus yard arena. Beat a zone and its shutter opens on the next.</p>'+_f([('e-zone-map','The sector map'),('e-zone-underpass','Underpass plaza'),('e-zone-freight','Freight yard and crane'),('e-zone-smelter','Smelter row'),('e-zone-glass','Glass quarter'),('e-zone-arena','Terminus yard arena'),('e-zone-shutter','The shutter opens')]))
for i,s in enumerate(secs):
    if s[0]=='The 2D beginnings': secs[i+1:i+1]=[INK2D,ZONES];break
for i,s in enumerate(secs):
    if s[0]=='The voxel prototype':
        secs[i]=(s[0],s[1],s[2]+'<h3>The voxel zones</h3>'+_f([('e-vox-underpass','Underpass'),('e-vox-freight','Freight yard'),('e-vox-smelter','Smelter row'),('e-vox-canyons','Smelter canyons at night'),('e-vox-glass','Glass quarter'),('e-vox-arena','Terminus arena'),('e-vox-gate','A gate falls and the next sector opens')]))
    if s[0]=='Ink and neon proof of concept':
        secs[i]=(s[0],s[1],s[2]+'<h3>Concept painting</h3>'+_f([('c6','Cold boot')]))
art('early-prototypes','Early Prototypes','From a night of pitch boards to a co-op mech game.','proto-world','From a night of pitch boards to a co-op mech game: every look we tried and every prototype we threw away, in the order it happened.',secs,stat=[('~100','pieces of art, from the first pitch boards to today'),('4','looks tried before the ink one stuck')])
# 03 hardlight
st,h2,pre,subs=split(frag('hardlight'))
art('hardlight','Prototype: Hardlight','The main game at the moment: concepts, the city, the ? stops.','hl-look7',re.sub('<.*?>','',pre) or 'Hardlight Raid started as one more prototype and became the game on Nov 15.',[(a.replace(': the ? stops',' stops') if 0 else a,'',b) for a,b in subs],stat=[('3','kinds of ? stop on every route')],extra_js=True)
# 04 cast
st,h2,pre,subs=split(frag('cast'))
art('cast','The cast','The State, the Krew, and the frames between.','cast-breaker',re.sub('<.*?>','',pre),[(a,'',b) for a,b in subs])
# 05 bosses
st,h2,pre,subs=split(frag('bosses'))
art('bosses','Bosses','The Juggernaut and the Warden.','boss-jugg-turn',re.sub('<.*?>','',pre),[(a,'',b) for a,b in subs],stat=[('2','guardians rigged and animated')])
# 06 look
st,h2,pre,subs=split(frag('look'))
art('look','The look','Mesh to ink: how the art is made.','look-ink-shader',re.sub('<.*?>','',pre),[(a,'',b) for a,b in subs])
# 07 propaganda
st,h2,pre,subs=split(frag('propaganda'))
lede=re.search(r'<p class="lede">(.*?)</p>',pre).group(1)
art('propaganda','Propag4nda and The World','Posters and signs from the city we are tearing down.','prop-state',lede,[('Posters and ads','',pre.replace(re.search(r'<p class="lede">.*?</p>',pre).group(0),''))])
# 08 sailout
st,h2,pre,subs=split(frag('sailout'))
lede=re.search(r'<p class="lede">(.*?)</p>',pre).group(1)
art('sailout','Prototype: SailOut','The second look: Bell-E and the Undercity.','so-undercity-night',lede,[(a,'',b) for a,b in subs])
# 09 credits
def li(name,who,what,link=None):
    n=f'<a href="{link}" target="_blank" rel="noopener"><b>{name}</b></a>' if link else f'<b>{name}</b>'
    return f'<li><span>{n}<br><span class="r">{who}</span></span><span class="r">{what}</span></li>'
art('credits','Credits','Who made it, what we used and what helped.','cast-dao','Thank you. Paid packs are used under their licences and are never redistributed.',[
 ('Humans','','<ul class="credits"><li><span><a href="https://discord.com/users/448952446040145931" target="_blank" rel="noopener"><b>kr0</b></a><br><span class="r">A game by</span></span></li><li><a href="https://discord.com/users/234709625113411594" target="_blank" rel="noopener"><b>mushislove</b></a><span class="r">Play testing, Spanish language regionalization</span></li><li><a href="https://mylovemhz.bandcamp.com/" target="_blank" rel="noopener"><b>My Love Mhz</b></a><span class="r">Music and SFX, including Finder Keeps</span></li><li><b>Dz33</b><span class="r">Lent their likeness or pseudonym</span></li><li><b>Y-hat</b><span class="r">Lent their likeness or pseudonym</span></li><li><b>Spooky Johnson</b><span class="r">Lent their likeness or pseudonym</span></li></ul>'),
 ('Unity assets','','<p class="lede">Used under the Unity Asset Store licence or the packs\' own licences.</p><ul class="credits">'+
   li('FRAME Project','LPSF, Unity Asset Store','Mech models and animations: Bell-E in SailOut, and motion for the Krew mechs')+
   li('Neon City Bundle and Neon Ads','Daelonik Artworks, Unity Asset Store','The SailOut city, its buildings and its screens','https://dlnkworks.com/')+
   li('Flat Kit: Toon Shading and Water','Dustyroom, Unity Asset Store','Toon shading in SailOut')+
   li('CircuitForms Mech_00','jimmys7777, itch.io','Modular mech used in the labs')+
   li('ProtoFactor mechs','ProtoFactor, Unity Asset Store','Enemy mech tests in the labs')+'</ul>'),
 ('Fonts','','<ul class="credits">'+li('Bangers','Vernon Adams, SIL Open Font Licence','Titles and the Metr0niks wordmark','https://fonts.google.com/specimen/Bangers')+li('Patrick Hand SC','SIL Open Font Licence','In-game cards','https://fonts.google.com/specimen/Patrick+Hand+SC')+'</ul>'),
 ('Art','','<p class="lede">The concept art, posters, character sheets and screen ads were made with AI image tools, then picked and approved by kr0. The game engine is Unity.</p>'),
 ('AI assistance','','<ul class="credits"><li><b>AI assistance</b><span class="r">Music, sound effects and Unity development</span></li></ul>')])
for a in ART:
    a['n']=f'{ART.index(a)+1:02d}'
    a['url']=f'/metr0niks/about/{a["id"]}'
Z='Metr<span class="z0" aria-hidden="true"></span>niks'
def esc(s): return html.escape(s,quote=True)
mega=''.join(f'<a class="mi" href="{a["url"]}"><img src="{IMG}{a["img"]}.webp" alt="" loading="lazy"><b>{a["t"]}</b><span>{a["d"]}</span></a>' for a in ART)+'<a class="mi" href="/metr0niks/about/" style="background:var(--pink);display:grid;place-items:center;box-shadow:4px 4px 0 #000"><b style="position:static;color:var(--ink);text-shadow:none">All articles →</b></a>'
drawer='<a href="/metr0niks/about/">Readme</a><a href="/metr0niks/about/credits">Credits</a>'+''.join(f'<a href="{a["url"]}"><img src="{IMG}{a["img"]}.webp" alt="">{a["t"]}</a>' for a in ART)+'<a class="btn" href="https://kr0nies.itch.io/metr0niks">Get it on itch.io</a>'
items=[{'t':'Readme','s':'/about','h':'/metr0niks/about/'}]
for a in ART:
    items.append({'t':a['t'],'s':'/about/'+a['id'],'h':a['url']})
    for h,_,_ in a['secs']: items.append({'t':h,'s':a['t'],'h':a['url']+'#sec-'+slug(h)})
def page(title,desc,body,cur,extra_js=False):
    on=lambda k:' class="on"' if cur==k else ''
    return f'''<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>{esc(title)}</title><meta name="description" content="{esc(desc)}"><link rel="icon" href="{AS}favicon.svg" type="image/svg+xml"><link rel="stylesheet" href="{AS}site.css"><link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Patrick+Hand+SC&display=swap"></head><body>
<div id="prog"></div>
<header class="nav" id="nav"><div class="bar"><a class="mark" id="logo" href="/metr0niks/" aria-label="Metr0niks home">{Z}</a>
<nav class="nl" aria-label="Main"><button type="button" id="aboutBtn" aria-expanded="false" aria-controls="mega"{on('about')}>Readme ▾</button><a href="/metr0niks/about/credits"{on('credits')}>Credits</a></nav><span class="grow"></span>
<button class="kbd" id="palBtn" type="button" aria-label="Search the site">Search <kbd>Ctrl K</kbd></button><a class="btn" href="https://kr0nies.itch.io/metr0niks">Get it on itch.io</a>
<button class="burger" id="burger" type="button" aria-label="Menu" aria-expanded="false"><i></i><i></i><i></i></button></div>
<div class="mega" id="mega"><div class="in">{mega}</div></div></header>
<div class="drawer" id="drawer">{drawer}</div>
<div class="pal" id="pal"><div class="box"><input id="palq" placeholder="Jump to an article or a section..." aria-label="Search"><ul id="pall"></ul></div></div>
<dialog id="lb"><img alt=""><p></p></dialog>
<main>{body}</main>
<div class="foot">Made by kr<span class="z0 sm" aria-hidden="true"></span> · <a href="/metr0niks/">Metr<span class="z0 sm" aria-hidden="true"></span>niks</a></div>
<script>window.SITE_ITEMS={json.dumps(items)};</script><script src="{AS}site.js" defer></script><script src="{AS}music.js" defer></script><script src="{AS}nav.js" defer></script>{f'<script src="{AS}stops.js" defer></script>' if extra_js else ''}
</body></html>'''
os.makedirs(A,exist_ok=True)
# hub
tiles=''
for i,a in enumerate(ART):
    c=' big' if i in(0,2) else ' wide' if i==3 else ''
    tiles+=f'<a class="tile reveal{c}" href="{a["url"]}"><img src="{IMG}{a["img"]}.webp" alt="" loading="lazy"><span class="go">Open</span><div class="t"><div class="n">{a["n"]}</div><h3>{a["t"]}</h3><p>{a["d"]}</p></div></a>'
tick=''.join(f'<span>{a["t"].upper()}</span><span>✦</span>' for a in ART*2)
hub=f'''<section class="hub-hero"><div class="bg"></div><div class="in"><div class="eyebrow">Readme</div><h1>Everything about <br>{Z}.</h1><p>The game, how it got made, the cast, the bosses, the look, and what comes next. Pick a file from the dossier.</p></div></section>
<div class="ticker"><div>{tick}</div></div><div class="wrap"><div class="grid">{tiles}</div></div>'''
open(A+'/index.html','w',encoding='utf8').write(page('Readme · Metr0niks','Everything about Metr0niks: the game, how it was made, the cast, the bosses and the look.',hub,'about'))
for i,a in enumerate(ART):
    p=ART[i-1];n=ART[(i+1)%len(ART)]
    toc=''.join(f'<a href="#sec-{slug(h)}" data-sec="sec-{slug(h)}">{h}</a>' for h,_,_ in a['secs'])
    stat=''.join(f'<div class="fact"><b>{x}</b><span>{y}</span></div>' for x,y in (a['stat'] or []))
    secs=''.join(f'<section class="sec reveal" id="sec-{slug(h)}">'+(f'<span class="stamp">{s}</span>' if s else '')+f'<h2>{h}</h2>{b}</section>' for h,s,b in a['secs'])
    body=f'''<nav class="crumbs" aria-label="Breadcrumb"><a href="/metr0niks/about/">Readme</a> / {a["t"]}</nav>
<div class="ahero"><div class="eyebrow">{a["n"]} · ARTICLE{(" · "+a["stamp"].upper()) if a["stamp"] else ""}</div><h1>{a["t"]}</h1><p>{a["lede"]}</p>{f'<div class="stats">{stat}</div>' if stat else ''}</div>
<div class="layout"><aside class="toc" aria-label="On this page"><div class="h">On this page</div>{toc}</aside><div><div class="mtoc">{toc}</div>{secs}</div></div>
<div class="pn"><a href="{p["url"]}"><img src="{IMG}{p["img"]}.webp" alt=""><div class="t"><small>← Previous</small><b>{p["t"]}</b></div></a><a class="next" href="{n["url"]}"><img src="{IMG}{n["img"]}.webp" alt=""><div class="t"><small>Next →</small><b>{n["t"]}</b></div></a></div>'''
    open(f'{A}/{a["id"]}.html','w',encoding='utf8').write(page(f'{a["t"]} · Metr0niks',a['d'],body,a['id'],a['js']))
shutil.copy(R+'/src/site.css',R+'/metr0niks/assets/site.css');shutil.copy(R+'/src/site.js',R+'/metr0niks/assets/site.js');shutil.copy(R+'/src/music.js',R+'/metr0niks/assets/music.js');shutil.copy(R+'/src/nav.js',R+'/metr0niks/assets/nav.js')
print('built',len(ART),'articles')

_ix=open(R+'/metr0niks/index.html',encoding='utf8').read()
if 'assets/music.js' not in _ix:
    _ix=_ix.replace('</body>','<script src="/metr0niks/assets/music.js" defer></script><script src="/metr0niks/assets/nav.js" defer></script></body>',1);open(R+'/metr0niks/index.html','w',encoding='utf8').write(_ix)
elif 'assets/nav.js' not in _ix:
    _ix=_ix.replace('</body>','<script src="/metr0niks/assets/nav.js" defer></script></body>',1);open(R+'/metr0niks/index.html','w',encoding='utf8').write(_ix)
# ---- cache buster: stamp ?v=<content hash> on every /metr0niks/assets/ URL in the pages and site.css
import hashlib,glob
def _stamp(path):
    t=open(path,encoding='utf8').read()
    def f(m):
        u=m.group(1);fp=R+u
        if not os.path.exists(fp): return m.group(0)
        return u+'?v='+hashlib.md5(open(fp,'rb').read()).hexdigest()[:8]
    t=re.sub(r'(/metr0niks/assets/[A-Za-z0-9_./-]+\.(?:webp|jpg|png|svg|mp4|ttf|css|js))(?:\?v=[0-9a-f]{8})?',f,t)
    open(path,'w',encoding='utf8').write(t)
# css/js first so the pages hash their final content
_stamp(R+'/metr0niks/assets/site.css')
for f in [R+'/metr0niks/index.html']+glob.glob(A+'/*.html'): _stamp(f)
print('stamped')
