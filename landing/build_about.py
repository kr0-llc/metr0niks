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
def art(id,t,d,img,lede,secs,stat=None,extra_js=False,navt=None):
    ART.append(dict(id=id,t=t,d=d,img=img,lede=lede,secs=secs,stat=stat,js=extra_js))
# 01 game
art('game','The game','What Metr0niks is, and who made it.','hl-title','Tear down the State one district at a time in a scrap-built mech, with a friend or on your own.',[
 ('What it is','',"<p class=\"lede\">Drop into a megacity that covers the whole world in Metr0niks, a fast co-op mech extraction brawler. Bolt your mech together from salvaged parts, each one a tradeoff between power, armour, speed and heat, then drive it through a State district in real time. Land your heavy weapon on the beat, hack the city's grid with Netsight to turn its own defences against it, and bring pillars and overpasses crashing down on the security forces hunting you. Take down the Juggernaut guarding the district's Uplink and fight your way to extraction, because scrap only counts if you get out. Lose the run and the alarm resets, but your garage stays, so every climb starts stronger.</p>"+figs([('hl-look7','The street at night'),('hl-span','Dropping an overpass on the enemy'),('mc-garage','The Krew garage')])),
 ('Get it','','<p class="lede">Download it on <a href="https://kr0nies.itch.io/metr0niks">itch.io</a>, or try the early <a href="https://metr0niks.web.app/">browser version</a> (it runs slower).</p>')])
# 02 early prototypes
secs=[]
for k in ['old','ideas','voxel','ink','labs']:
    st,h2,pre,subs=split(frag(k));secs.append((h2,st,pre+''.join(f'<h3>{a}</h3>{b}' for a,b in subs)))
art('early-prototypes','Early Prototypes','From a night of pitch boards to a co-op mech game.','proto-world','Every look we tried and every prototype we threw away, in the order it happened: a 2.5D cartoon, a voxel city, an ink proof of concept and a handful of labs.',secs,stat=[('~100','pieces of art, from the first pitch boards to today'),('4','looks tried before the ink one stuck')])
# 03 hardlight
st,h2,pre,subs=split(frag('hardlight'))
art('hardlight','Prototype: Hardlight','The main game at the moment: concepts, the city, the ? stops.','c1',re.sub('<.*?>','',pre) or 'Hardlight Raid started as one more prototype and became the game on Nov 15.',[(a.replace(': the ? stops',' stops') if 0 else a,'',b) for a,b in subs],stat=[('3','kinds of ? stop on every route')],extra_js=True)
# 04 cast
st,h2,pre,subs=split(frag('cast'))
art('cast','The cast','The State, the Krew, and the frames between.','cast-elite',re.sub('<.*?>','',pre),[(a,'',b) for a,b in subs])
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
art('credits','Credits','Who made it, and what helped.','cast-dao','Thank you.',[('The team','','<ul class="credits"><li><a href="https://discord.com/users/234709625113411594" target="_blank" rel="noopener"><b>mushislove</b></a><span class="r">Play testing, Spanish language regionalization</span></li><li><a href="https://mylovemhz.bandcamp.com/" target="_blank" rel="noopener"><b>My Love Mhz</b></a><span class="r">Music and SFX</span></li><li><b>Third-party assets</b><span class="r">List coming</span></li></ul>'),
 ('AI contributions','','<ul class="credits"><li><span><a href="https://gemini.google.com/" target="_blank" rel="noopener"><b>Gemini</b></a> and <a href="https://claude.ai/" target="_blank" rel="noopener"><b>Claude</b></a></span><span class="r">Music, sound effects and Unity development</span></li></ul>')])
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
<script>window.SITE_ITEMS={json.dumps(items)};</script><script src="{AS}site.js" defer></script>{f'<script src="{AS}stops.js" defer></script>' if extra_js else ''}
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
<div class="ahero"><div class="eyebrow">{a["n"]} · ARTICLE</div><h1>{a["t"]}</h1><p>{a["lede"]}</p>{f'<div class="stats">{stat}</div>' if stat else ''}</div>
<div class="layout"><aside class="toc" aria-label="On this page"><div class="h">On this page</div>{toc}</aside><div><div class="mtoc">{toc}</div>{secs}</div></div>
<div class="pn"><a href="{p["url"]}"><img src="{IMG}{p["img"]}.webp" alt=""><div class="t"><small>← Previous</small><b>{p["t"]}</b></div></a><a class="next" href="{n["url"]}"><img src="{IMG}{n["img"]}.webp" alt=""><div class="t"><small>Next →</small><b>{n["t"]}</b></div></a></div>'''
    open(f'{A}/{a["id"]}.html','w',encoding='utf8').write(page(f'{a["t"]} · Metr0niks',a['d'],body,a['id'],a['js']))
shutil.copy(R+'/src/site.css',R+'/metr0niks/assets/site.css');shutil.copy(R+'/src/site.js',R+'/metr0niks/assets/site.js')
print('built',len(ART),'articles')
