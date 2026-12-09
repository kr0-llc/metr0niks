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
STAMPS={'early-prototypes':'Oct 23 to Nov 8','hardlight':'Nov 1 to now','cast':'The cast','bosses':'Nov 2026','look':'Oct 2026 to now','levels':'Oct 2026 to now','propaganda':'The world','sailout':'Nov 29 to now','unity':'Dec 2026'}
def art(id,t,d,img,lede,secs,stat=None,extra_js=False,navt=None,stamp=''):
    ART.append(dict(id=id,t=t,d=d,img=img,lede=lede,secs=secs,stat=stat,js=extra_js,stamp=STAMPS.get(id,'')))
# 01 game
def card(n,t,d): return f'<div class="lcard"><span class="ln">{n}</span><h3>{t}</h3><p>{d}</p></div>'
WHATIS='<p class="slug">Tear down the State one district at a time in a scrap-built mech, with a friend or on your own.</p><p class="lede">Metr0niks is a fast co-op mech brawler set in a megacity that covers the whole world. Bolt a mech together from salvaged parts in the Krew garage, pick a district on the city map and take it in an <b>op</b>: a run of missions that ends at the district\'s Uplink. Drive and shoot in real time, land your heavy weapon on the beat, hack the grid with Netsight, take down the guardian the State sends and extract, because scrap only counts if you get out.</p>'
LOOP=''.join([card('1','Build','In the Krew garage you bolt a mech together from salvaged parts. Every part is a tradeoff between power, armour, speed and heat.'),
 card('2','Pick a district','The city map shows the districts in story order. Choose an op: the Undercity first, then the Foundry Belt, with more to come.'),
 card('3','Run the missions','Each op is a fixed route of missions: hold a zone, escort a truck, plant charges, raid the Uplink. Real-time driving and shooting, solo or with a friend.'),
 card('4','Take a ? stop','Between missions the route stops at a Chapel, a Night Bazaar or a Defector. One choice a visit: a vow, a weapon, a deal, or walk on.'),
 card('5','Take the Uplink','Splice the relays, hack the Uplink and the State answers with its guardian. Bring it down, hold E at the Uplink and extract. Lose a mission and the op restarts, but your garage stays.')])
def chip(t,q=False,d=0): return f'<span class="rchip{" q" if q else ""}" style="animation-delay:{d:.1f}s">{t}</span>'
def route(name,steps,live=True):
    out='';d=0
    for s in steps:
        out+=chip(s,s=='?',d);d+=1.1
    return f'<div class="rt{"" if live else " soon"}"><span class="rn">{name}</span><div class="rc">{out}</div>'+('' if live else '<span class="rs">coming</span>')+'</div>'
MAP='<div class="routes" aria-label="Op routes">'+route('Op 1 · Undercity',['First Light','?','Uplink'])+route('Op 2 · Foundry Belt',['Convoy','?','Sabotage','?','Uplink'])+route('Op 3 · Ministry Core',['Sabotage','?','Convoy','?','Sabotage','Uplink'],False)+route('Op 4 · Glass Quarter',['Sabotage','?','Convoy','?','Uplink'],False)+'</div>'+figs([('ui-map','The campaign map: districts joined by the Krew route'),('ui-splash','Drop splash')])
MISSIONS='<div class="loop fun">'+''.join([card('First Light','Clean up the block','Op 1\'s first mission: break the State\'s cameras and patrol drones, then hold a block through three waves. A solo pilot\'s first run opens with training.'),card('Liberation','Hold the zone','Hold a block of the district through five waves.'),card('Uplink raid','Hack and extract','Splice the relays and hack the Uplink. The State sends its guardian: bring it down, then hold E at the Uplink and get out.'),card('Convoy','Escort the truck','The truck only moves while you are near it. Lose it and you lose the mission.'),card('Sabotage','Blow the sites','Plant charges at guarded sites before the State pins you down.')])+'</div>'
FUN=''.join([card('◆','Rhythmic hit mechanics','Your heavy weapon charges on its own and rewards a release on the beat.'),
 card('◆','Netsight','Press Tab and the street turns into the State\'s grid. Trace finds its cameras, vaults and units, and your powers turn its own defences against it.'),
 card('◆','Mech customization from scavenged parts','A bigger gun makes you slower and hotter. Upgrades sharpen a weapon, never add raw stats.'),
 card('◆','Big fights at the Uplink','The Juggernaut and the Warden each have a body to read: strip the riders, break the legs, wait for the core.'),
 card('◆','Field repair robots','Broken droids lie around every district. Fix one and call it in for armour or Overclock, before the State\'s drones steal it.'),
 card('◆','Better together','Everything works solo. In co-op you add Tandem Perfects and a shield partner while the other flanks.')])
WORLD='<p class="lede">Metr0niks is a city that covers the planet, with almost no wilderness left. It is run by <b>The State</b> and its open cronies, the megacorps, whose riot drones, police walkers and rooftop snipers keep every district in line. Their Uplinks, lit comms towers on the skyline, tie it all to one grid.</p><p class="lede">You are <b>the Krew</b>: libertarians from the favelas and the underbelly who scrap mechs together out of what the city throws away. Dao runs the garage, Dz33 hacks, Spooky J turns the wrenches, and you pilot. Take the city one district at a time, from the Undercity to the Foundry Belt and beyond.</p>'
TLDR='<div class="tldr"><b>TL;DR</b><p>A fast, arcade co-op mech brawler on a city map. Build a scrap mech in the garage, take a district\'s op mission by mission, beat the guardian at its Uplink and get out with the scrap. Lose a mission and the op restarts, but your garage stays.</p><p>New in the Dec 8 build: field repair robots, Netsight vision, a new HUD and a bolder look. <a href="/metr0niks/about/hardlight#sec-the-dec-8-update">What changed</a></p><p><a class="btn" href="https://kr0nies.itch.io/metr0niks">Get it on itch.io</a></p></div>'
art('game','The game','What Metr0niks is, in a minute.','c4','A fast co-op mech brawler: build a scrap mech, take the city district by district.',[
 ('TL;DR','',TLDR),
 ('What it is','',WHATIS+figs([('c1','Hardlight Raid (concept art)'),('c4','Netsight turns the city into a grid (concept art)'),('c5','Red-line transit (concept art)')])+figs([('mc-garage','The Krew garage at night')])),
 ('How a run plays','','<div class="loop">'+LOOP+'</div>'+figs([('c2','Twin seat'),('c3','Skyline cut')])),
 ('The city map','','<p class="lede">The campaign is a map of the city. Each district is an op: a fixed route of missions and ? stops that ends at its Uplink. Only the first two ops are playable today.</p>'+MAP),
 ('Five kinds of mission','',MISSIONS),
 ("What's fun",'','<div class="loop fun">'+FUN+'</div>'),
 ('A taste of the world','',WORLD)])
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
art('hardlight','Prototype: Hardlight','The game today: the Dec 8 update, Netsight, the HUD and the ? stops.','hl-look7',re.sub('<.*?>','',pre) or 'Hardlight Raid started as one more prototype and became the game on Nov 15.',[(a.replace(': the ? stops',' stops') if 0 else a,'',b) for a,b in subs],stat=[('3','kinds of ? stop on every route')],extra_js=True)
# 04 cast
st,h2,pre,subs=split(frag('cast'))
art('cast','The cast','The State, the Krew, and the frames between.','cast-breaker',re.sub('<.*?>','',pre),[(a,'',b) for a,b in subs])
# 05 bosses
st,h2,pre,subs=split(frag('bosses'))
art('bosses','Bosses','The Juggernaut and the Warden.','boss-jugg-turn',re.sub('<.*?>','',pre),[(a,'',b) for a,b in subs],stat=[('2','guardians rigged and animated')])
# 06 look
st,h2,pre,subs=split(frag('look'))
art('look','The look','Every look and shader we tried, from the first tests to today\'s Bold look.','look-ink-shader',re.sub('<.*?>','',pre),[(a,'',b) for a,b in subs])
# 07 levels
def _p(t): return f'<p class="lede">{t}</p>'
LV=[
 ('Seeded voxel cities','Oct 31 to Nov 1',
  _p('Before Hardlight, a map was one long strip of destructible voxels, and every building had to break. The first question was whether a generator could draw that city for us. Five sketches, each a different street grammar from one seed: the strip we already had, terraces cut into a hill, a glass grid, rings of ruins round an arena, and canal islands joined by bridges.')+
  _f([('lv-cl-overpass','Overpass Canyon: a deck over a lot grid, pillars every 12 m'),('lv-cl-terraces','Hillside Terraces: a heightfield cut into steps'),('lv-cl-glass','Glass Grid: towers that rise toward the centre'),('lv-cl-ring','Ring Ruins: rubble, mid-rise and towers round a clear arena'),('lv-cl-canal','Canal Districts: islands with bridges as chokepoints')])+
  '<h3>Raid Lab</h3><p>Then the same idea in the ink look. Raid Lab built a raid district from a seed twice, once in the browser and once in Unity, and both had to agree to the last block so one seed always meant one district. Districts were 192 m square with 12 m streets, sized for 10 m mechs.</p>'+
  _f([('lv-rl-overview','Raid Lab, seed 4, in the browser'),('lv-rl-unity','The same seed in Unity'),('lv-rl-street','Street level'),('lv-rl-net','Netsight view of seed 11')])),
 ('Endless city: Metro Lab','Nov 2 to Nov 8',
  _p('The biggest swing at an endless map. Metro Lab planned a whole metropolis from one seed: avenues, highways, rail, districts and lots on 8 m cells. Only the part near the camera was cut into voxel chunks and streamed in, with a box skyline beyond, so the city could keep going in every direction. A Manhattan-sized plan built in about 140 ms and ran at 250 to 350 fps.')+
  _f([('lv-ml-manhattan','A Manhattan-sized plan from one seed'),('lv-ml-network','Road and rail networks drawn over the city'),('lv-ml-megablock','A megablock and its elevated line'),('lv-ml-walk','Walking the avenue at mech height'),('lv-ml-bazaar','A kit bazaar piece up close')])+
  '<h3>What it taught us</h3><p>It worked as tech, but every district came out of the same street grammar, so the city read clean and repetitive however the sliders were set. And it spent its detail evenly over kilometres while a raid only uses a few hundred metres. The ideas that stayed: a plan kept separate from the geometry, streaming with budgets, and a skyline that makes the edge of a map feel like more city.</p>'),
 ('Concept art for the city','Nov 2 to Nov 6',
  _p('Meanwhile we painted the places we wanted to fight in. kr0 kept these as level references: long avenue canyons, a stacked highway interchange, a plaza under siege, a rail junction and a factory district. They are the brief every map since has been measured against.')+
  _f([('lv-cc-avenue','Avenue canyon'),('lv-cc-interchange','Stacked interchange'),('lv-cc-plaza','Plaza siege'),('lv-cc-junction','Junction station'),('lv-cc-factory','Cyber factory')])),
 ('From seeds to authored maps','Nov 16 to Nov 23',
  _p('The Foundry Belt, op 2, started life as a generated district too. A generator laid out its zones and placed every raid\'s sites, and any seed gave a new layout.')+
  _f([('lv-fb-seed-map','A generated Foundry Belt, seed 42: the plan'),('lv-fb-seed-iso','The same seed from above')])+
  '<h3>A few solid maps</h3><p>Generated variety kept giving us levels that did not play well: routes too open, cover in the wrong places, nothing to remember a place by. On Nov 23 kr0 called it: no more generated or multiple maps, just "a few solid well designed maps" built from our kits. A map is now hand-placed data, the seed no longer moves the layout, and the Undercity was the first map built that way.</p>'),
 ('The Foundry Belt','Nov 16 to Nov 24',
  _p('The State\'s armour foundry: furnace halls, slag yards and cooling towers, where the Krew first runs a Convoy and a Sabotage. It went through more rounds than any other map.')+
  '<h3>The plan and the paintings</h3><p>A district map came first, with zones, hazards and each mission\'s route on one sheet, then concept paintings of the industry and three looks for the building kit. kr0 liked all three and asked for a mix.</p>'+
  _f([('lv-fb-map','The first district map: zones, hazards and routes'),('lv-fb-furnace','Blast furnace'),('lv-fb-street','The key street'),('lv-fb-tower','Cooling tower'),('lv-fb-kit-a','Kit look A: bright and graphic'),('lv-fb-kit-b','Kit look B: clean industrial'),('lv-fb-kit-c','Kit look C: soot and dystopia')])+
  '<h3>Playable, then a kit</h3><p>Op 2 was first playable on Nov 19 with plain blocks. A modular city kit followed on Nov 20 so the buildings stopped looking random and stayed fast: housing, works, chimneys and towers that snap to one grid.</p>'+
  _f([('lv-fb-op2','Nov 19: the Convoy depot, first playable'),('lv-fb-kitoff','Nov 20: the street before the kit'),('lv-fb-kiton','The same street with the kit'),('lv-fb-high','Kit roofs from above at night'),('lv-fb-stack','A chimney stack and the towers'),('lv-fb-bridge','A conveyor bridge over a canyon street'),('lv-fb-tenements','Workers\' tenements')])+
  '<h3>Authored, then hotter</h3><p>On Nov 23 the Foundry became one authored map. Rounds of furnace light, smog and slag followed. It still did not read as a mega factory, so the next critique asked: should part of it be inside? That led to a casting hall over the Convoy run.</p>'+
  _f([('lv-fb-authored','Nov 23: the authored map from the south'),('lv-fb-gate','The Convoy\'s furnace gate'),('lv-fb-depot-night','The depot at night'),('lv-fb-smog','Nov 24: smog over the depot'),('lv-fb-inside','The furnace gate today, next to a 2D mock of going inside')])),
 ('Foundry 2','Dec 1 to now',
  _p('Foundry 2 is a new map, not another pass. It is laid out bigger, in three tiers (the ground, decks at 8 m and 16 m) round a slag pit, with a war works where the State builds its machines, and the Uplink raid ends on an open floor where the Warden waits. A grey-box version tested the layout and the missions; since Dec 6 the map is being built in SailOut from a new industrial asset pack, for the Uplink raid only, ending inside a walk-in war factory. See SailOut: Foundry v2 below.')+
  _f([('lv-f2-top','The grey-box layout from above'),('lv-f2-deck','The 8 m deck over a canyon'),('lv-f2-reactor','The reactor block in grey box')])+
  '<h3>Concept art: nine areas</h3><p>Made on Dec 2 on Scenario from written prompts only, in the ink-comic night look, with tiny workers and 2 m doors for scale. Three areas are fully indoor. These are first drafts kr0 has not marked yet, so none of them is final.</p>'+
  _f([('lv-f2c-rail','Rail depot'),('lv-f2c-pipe','Pipe canyon'),('lv-f2c-refinery','Refinery quarter'),('lv-f2c-works','War works hall (indoor)'),('lv-f2c-smelt','Smelting hall (indoor)'),('lv-f2c-tunnel','Service tunnel (indoor)'),('lv-f2c-warden','The Warden\'s floor'),('lv-f2c-slag','Slag pit'),('lv-f2c-reactor','Reactor block'),('lv-f2c-works-b','War works hall, second view'),('lv-f2c-works-c','War works hall, third view'),('lv-f2c-smelt-b','Smelting hall, second view'),('lv-f2c-smelt-c','Smelting hall, third view')])),
 ('The Undercity','Nov 2 to now',
  _p('Op 1, where every run starts: slums stacked under the highways, a market in the pillars, megablocks and a State podium at the far end. It started as concept paintings kr0 kept, and it has been rebuilt round after round since.')+
  _f([('lv-uc-valley','Concept: the valley under the decks'),('lv-uc-market','Concept: the market'),('lv-uc-stacks','Concept: the stacks'),('lv-uc-terrace','Concept: a stack terrace')])+
  '<h3>Neon, signs and a floor</h3><p>Nov 22: kr0 asked for the district to be cooler, with Kowloon walled city and favela ideas. Props got grounded, the street got a real floor, the old neon came back by shop kind with rain and warm fog at night, and kr0\'s kit housing went over the voxel blocks.</p>'+
  _f([('lv-uc-v3','Grounded props and a laid-out floor'),('lv-uc-passa','Pass A: neon and rain at night'),('lv-uc-passb','Pass B: kit housing from above')])+
  '<h3>The first authored map</h3><p>Nov 23, pass C: one hand-placed map of whole kit buildings, with the insertion, the relays and the Uplink placed on purpose. A swarm of look passes followed: skyline edges, lanes, market and the State podium.</p>'+
  _f([('lv-uc-passc','Pass C: the authored layout from above'),('lv-uc-tour','The market square'),('lv-uc-high','The district from high up'),('lv-uc-lane','A narrow lane at night')])+
  '<h3>Playable first, then the waves changed</h3><p>Nov 25: kr0 asked for a map that plays well before more polish. Shootable hazards went into every mission: a few deliberate hits trip a prop that hurts the State, not you. On Nov 30 the Uplink raid stopped coming in waves; it is now a steady stream that answers each splice, and only Liberation keeps waves.</p>'+
  _f([('lv-uc-kite','Nov 25: kiting the first wave'),('lv-uc-boss','The Juggernaut answers the Uplink')])+
  '<h3>Ads, roads and edges</h3><p>Nov 30 to Dec 1: holograms and ad screens placed by street and wall logic, roads that read as roads and join up, and clearances under the decks. The same Undercity was also rebuilt in a second look, on the <a href="/metr0niks/about/sailout">SailOut</a> page.</p>'+
  _f([('lv-uc-holo','Holograms over the Liberation square'),('lv-uc-deck','The overpass deck'),('lv-uc-screens','Market screens'),('lv-uc-gate','The walled gateway'),('lv-uc-w1high','The district at night from high up'),('lv-uc-w1top','The whole map from above')])),
]

LV.append(('SailOut: the Undercity rebuilt','Nov 30 to now',
  _p('The same op 1 map, tried a second time in the <a href="/metr0niks/about/sailout">SailOut</a> look. The first attempt looked wrong: buildings that read as illogical and ads that made no sense. So on Nov 30 it was started again from scratch, section by section, copying whole sections from the Neon City asset demos instead of inventing buildings: a slums island, an avenue, a megablock row and a State podium, with the Uplink terminal at the far end.')+
  _f([('so-undercity-street','Street level in the Neon City look'),('so-undercity-night','The Undercity at night'),('so-rooftops','Toon rooftops from above')])+
  '<h3>One walkable run</h3><p>The first job was a route you can actually walk: three relays (a slum roof one jet jump up, an overpass over the avenue, the megablock plaza) and the terminal on the podium, about 780 m end to end. A route test drove the real mech controller along it, and a built overpass fills a gap the demos left. Then the seams between sections were closed, and rings of far towers were added so the edges read as city rather than a dark floor. Along the way a bug in the toon lighting was found that made some glowing materials brighter on every Play, and fixed.</p>'+
  '<h3>Making it feel like one city</h3><p>Dec 2 review: the run still felt like islands joined by empty ground. The plan is eleven beats from the drop to the Uplink deck: Krew turf in the slums, a State checkpoint gate, a loud avenue, the overpass, a clean corporate gate, a cold megablock row, the plaza, and a red State forecourt before the terrace stairs. Most of it already went in that day: a gate at each seam, frontage along the back streets, overpass railings and lights, lane ends that finish in garage mouths or loops, ground detail like kerbs and drains, and lights on every street.</p>'+
  _f([('lv-so-dusk-avenue','The avenue at dusk, toon look'),('lv-so-looks','One avenue spot in several looks')])+
  '<h3>Frame time</h3><p>Merging draws per material cut the heaviest spots from about 25 to 34 ms to about 12 to 14 ms at the worst route poses, and it has been trimmed further since. The finished map is still being walked and checked.</p>'))
LV.append(('SailOut: Foundry v2','Dec 1 to now',
  _p('Foundry v2 is a SailOut level built from a real industrial asset pack, like the Neon City packs, rather than 1 m voxels. A builder turns a layout file into ground and pit, decks at 8 and 16 m, stairs, ramps and enclosed halls, each with doors and lights. On Dec 6 it became the Foundry\'s Uplink map: relays on a stove deck, a conveyor bridge and the line hall floor, then a gate into a war factory where the State builds its machines, with the Warden\'s floor inside. It plays from drop to extract. More on the <a href="/metr0niks/about/sailout">SailOut</a> page.')+_f([('so-works-hall','The war factory from its south door'),('so-works-terminal','The Uplink terminal on the factory floor'),('so-works-line','The line hall')])))
art('levels','Levels','How the maps evolved: generated cities, the Foundry, the Undercity and SailOut.','lv-fb-furnace','How our maps evolved: from seeded voxel cities and an endless streamed metropolis to a few hand-built maps, with every round of the Foundry Belt and the Undercity.',LV,stat=[('4','generated-map experiments before authored maps'),('2','playable districts today')])
# 08 propaganda
st,h2,pre,subs=split(frag('propaganda'))
lede=re.search(r'<p class="lede">(.*?)</p>',pre).group(1)
art('propaganda','Propag4nda and The World','Posters and signs from the city we are tearing down.','prop-state',lede,[('Posters and ads','',pre.replace(re.search(r'<p class="lede">.*?</p>',pre).group(0),''))])
# 08 sailout
st,h2,pre,subs=split(frag('sailout'))
lede=re.search(r'<p class="lede">(.*?)</p>',pre).group(1)
art('sailout','Prototype: SailOut','The second look: Bell-E, the Undercity and the Foundry.','so-undercity-night',lede,[(a,'',b) for a,b in subs])
# 09 unity
UT='<div class="tldr"><b>TL;DR</b><p>Metr0niks runs on Unity 6 with URP, but the game\'s rules do not live in the engine. They are plain C# that ticks at a fixed rate and knows nothing about graphics. Unity draws them, plays them and ships them. That split is what lets a small team, me plus a crew of AI agents, test fast and keep co-op in sync.</p></div>'
UCREW='<div class="loop">'+''.join([card('1','Plan','An architect agent checks the change against the design doc before any code is written.'),card('2','Build','An implementer writes it, with a test for every rule it touches.'),card('3','Juice','A juicer adds the feel: hit-stop, camera punch, particles, sound. Views only, never the rules.'),card('4','Review','A separate reviewer reads it cold. No agent ever grades its own work.'),card('5','Verify','A verifier runs the tests, plays it, captures it and only then lands it.')])+'</div>'
UTIERS='<div class="loop fun">'+''.join([card('0','Tools','Docs, data files and tooling checks. Seconds, on every push.'),card('1','Rules','Every engine-free test runs under plain .NET with no Editor open. Minutes, on every rules change.'),card('2','Unity','Views, HUD, kit, networking. Only the tests a change touches, in a real Editor.'),card('3','Nightly','Long autopilot runs, seed sweeps and play-mode tests. Before a release, not on every tweak.')])+'</div>'
art('unity','Built with Unity','How we use Unity: rules outside the engine, an agent crew, tests in tiers.','look-ink-shader','How Metr0niks is put together in Unity: the rules live outside the engine, a crew of AI agents builds it with me, tests run in tiers, and the Editor gets out of the way.',[
 ('TL;DR','',UT),
 ('Unity 6 and URP','','<p class="lede">The game is built in Unity 6 on the Universal Render Pipeline. URP carries the look: the ink outlines and hatching we wrote as our own shaders, and the bold toon shading that is the default look today. Unity\'s Input System gives you remappable keys, Netcode for GameObjects carries co-op, and the same project builds for Windows, Linux, Mac and the browser.</p>'+figs([('look-ink-shader','The ink shader in Unity'),('hl-look7','Hardlight in the toon look'),('lab-proto-ink','An early ink test')])),
 ('The rules live outside the engine','','<p class="lede">Everything that decides what happens, damage, heat, waves, scrap, the campaign, sits in engine-free C# assemblies that cannot even see Unity. The simulation ticks 60 times a second on its own clock, draws from seeded random numbers and takes one input record per pilot per tick.</p><p class="lede">That buys three things. A run can be replayed exactly from its inputs. In co-op every machine runs the same rules from the same inputs and compares a fingerprint of the game state, so drift gets caught instead of guessed at. And the rules can be tested without starting Unity at all. Unity\'s job is the view: it reads the simulation, draws it and adds the feel on top.</p>'),
 ('A crew of AI agents','','<p class="lede">I make every call on Metr0niks: the design, the look, what is canon. The building is done with a crew of AI agents, each with one job, run in order for every playable slice. Specialists join when a change needs them: a game-feel critic that can block a slice that is not fun, an exploit hunter, a lore keeper, a tech artist for shaders, a visual critic hunting broken walls and floating props, a playtester.</p>'+UCREW),
 ('Tests in tiers','','<p class="lede">Unity test runs used to take hours, because even a pure rules test needed an Editor. Now the tests are a pyramid: run the lowest tier that covers a change and go up only when it passes.</p>'+UTIERS),
 ('Keeping the Editor fast','','<p class="lede">Unity Editors are heavy, and with several agents working at once they used to be the bottleneck. A few things changed that.</p><ul><li><b>Compile checks without an Editor.</b> A small tool reuses Unity\'s own compiler settings and checks that every assembly builds in about 10 to 25 seconds, so broken code never waits for an Editor.</li><li><b>Asset packs as links.</b> Store packs are big and their licences keep them out of the repo. One copy lives on disk and every working copy links to it instead of holding its own.</li><li><b>Unity Accelerator.</b> A local cache server shares asset imports, so a fresh Editor reuses work another one already did.</li><li><b>A cap on Editors.</b> Only so many run at once, and a watchdog closes the ones that hang or get left behind.</li></ul>'),
 ('Tools inside the Editor','','<p class="lede">Most of the tools are small and practical.</p><ul><li><b>The Lab.</b> An arena where you can spawn any unit, take control of it and tune numbers live.</li><li><b>Dev console and scenarios.</b> Jump straight to the Juggernaut, a hazard or a co-op setup and replay it.</li><li><b>One-click builds.</b> Menu items build scenes, bake kits and run a shader check before every release.</li><li><b>Capture probes.</b> Turntables and frame grabs of the mechs and bosses for animation reviews.</li></ul><p class="lede">Next up is a map editor inside Unity, so the hand-built maps can be laid out with snapping and checks instead of by hand in data files.</p>')],
 stat=[('60','rule ticks a second, outside the engine'),('4','test tiers, from seconds to nightly')])
# 10 credits
def li(name,who,what,link=None):
    n=f'<a href="{link}" target="_blank" rel="noopener"><b>{name}</b></a>' if link else f'<b>{name}</b>'
    return f'<li><span>{n}<br><span class="r">{who}</span></span><span class="r">{what}</span></li>'
art('credits','Credits','Who made it, what we used and what helped.','cast-dao','Thank you. Paid packs are used under their licences and are never redistributed.',[
 ('Humans','','<ul class="credits"><li><a href="https://discord.com/users/448952446040145931" target="_blank" rel="noopener"><b>kr0</b></a><span class="r">Concept and Production</span></li><li><a href="https://discord.com/users/234709625113411594" target="_blank" rel="noopener"><b>mushislove</b></a><span class="r">Play testing, Spanish language regionalization</span></li><li><a href="https://mylovemhz.bandcamp.com/" target="_blank" rel="noopener"><b>My Love Mhz</b></a><span class="r">Music and SFX, including Finder Keeps</span></li><li><a href="https://www.artstation.com/stumoya" target="_blank" rel="noopener"><b>Stumoya</b></a><span class="r">3D modeling and animation, including the Juggernaut</span></li><li><b>Dz33</b><span class="r">Lent their likeness or pseudonym</span></li><li><b>Y-hat</b><span class="r">Lent their likeness or pseudonym</span></li><li><b>Spooky Johnson</b><span class="r">Lent their likeness or pseudonym</span></li></ul>'),
 ('Unity assets','','<p class="lede">Used under the Unity Asset Store licence or the packs\' own licences.</p><ul class="credits">'+
   li('FRAME Project','LPSF, Unity Asset Store','Mech models and animations: Bell-E in SailOut, and motion for the Krew mechs')+
   li('Neon City Bundle and Neon Ads','Daelonik Artworks, Unity Asset Store','The SailOut city, its buildings and its screens','https://dlnkworks.com/')+
   li('Flat Kit: Toon Shading and Water','Dustyroom, Unity Asset Store','Toon shading in SailOut')+
   li('CircuitForms Mech_00','jimmys7777, itch.io','Modular mech used in the labs')+
   li('ProtoFactor mechs and Maintenance Orb','ProtoFactor, Unity Asset Store','Enemy mech tests in the labs, and the field repair droids')+
   li('Industrial Zone','Big Medium Small, Gumroad','The Foundry in SailOut')+'</ul>'),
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
<a class="btn" href="https://kr0nies.itch.io/metr0niks">Get it on itch.io</a>
<button class="burger" id="burger" type="button" aria-label="Menu" aria-expanded="false"><i></i><i></i><i></i></button></div>
<div class="mega" id="mega"><div class="in">{mega}</div></div></header>
<div class="drawer" id="drawer">{drawer}</div>

<dialog id="lb"><img alt=""><p></p></dialog>
<main>{body}</main>
<div class="foot">Made by kr<span class="z0 sm" aria-hidden="true"></span> · <a href="/metr0niks/">Metr<span class="z0 sm" aria-hidden="true"></span>niks</a></div>
<script src="{AS}site.js" defer></script><script src="{AS}music.js" defer></script><script src="{AS}nav.js" defer></script>{f'<script src="{AS}stops.js" defer></script>' if extra_js else ''}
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
