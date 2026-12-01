/* Music: plays by default (when the browser allows, else on the first tap), fades in, keeps playing across pages (see nav.js),
   hover for volume + track info, pauses when the tab is hidden, remembers mute and volume. */
(function(){
if(window.__m0music)return;window.__m0music=true;
var SRC=window.M0_MUSIC_SRC||'/metr0niks/assets/music/finder-keeps.mp3',COVER=window.M0_MUSIC_COVER||'/metr0niks/assets/music/finder-keeps-cover.jpg',KEY='m0music',VKEY='m0vol',TITLE='Finder Keeps',ARTIST='My Love Mhz',LINK='https://mylovemhz.bandcamp.com/album/finder-keeps',FADE=2800;
function get(k,s){try{return(s?sessionStorage:localStorage).getItem(k)}catch(e){return null}}
function set(k,v,s){try{(s?sessionStorage:localStorage).setItem(k,v)}catch(e){}}
var vol=parseFloat(get(VKEY));if(!(vol>=0&&vol<=1))vol=.3;
var coarse=matchMedia('(pointer: coarse)').matches;
var css='.m0w{position:fixed;left:max(14px,env(safe-area-inset-left,0px));bottom:max(14px,env(safe-area-inset-bottom,0px));z-index:80;opacity:0;pointer-events:none}'
+'.m0w.show{opacity:1;pointer-events:auto;animation:m0gin .9s steps(1) 1}'
+'@keyframes m0gin{0%{opacity:0;transform:translateX(-10px)}12%{opacity:1;transform:translateX(8px);filter:hue-rotate(80deg) saturate(2)}24%{opacity:.2;transform:translateX(-5px)}38%{opacity:1;transform:translateX(4px);clip-path:inset(0 0 50% 0)}52%{opacity:.4;transform:none;clip-path:inset(0)}66%{opacity:1;transform:translateX(-2px);filter:contrast(1.5)}100%{opacity:1;transform:none;filter:none;clip-path:none}}'
+'.m0t{position:absolute;left:54px;bottom:0;min-height:44px;display:flex;align-items:center;gap:10px;max-width:calc(100vw - 96px);background:rgba(13,13,16,.94);border:2px solid #ff4f9a;border-left-width:6px;border-radius:8px;padding:6px 14px 6px 12px;font:12.5px/1.3 system-ui,-apple-system,sans-serif;color:#e8e6e1;box-shadow:4px 4px 0 #000;opacity:0;pointer-events:none;white-space:nowrap}'
+'.m0t b{display:block;font:400 15px/1 "Bangers","Impact",sans-serif;letter-spacing:.14em;text-transform:uppercase;color:#38e1ff;margin-bottom:2px}'
+'.m0t .np{display:block;color:#f4ecdc;overflow:hidden;text-overflow:ellipsis}.m0t .hint{display:block;color:#ff4f9a;font-style:normal;margin-top:1px}'
+'.m0t .dot{flex:none;width:9px;height:9px;border-radius:50%;background:#ff4f9a;box-shadow:0 0 8px #ff4f9a;animation:m0blink 1s steps(1) infinite}@keyframes m0blink{50%{opacity:.2}}'
+'.m0t.on{animation:m0tx 6s steps(1) forwards}'
+'@keyframes m0tx{0%{opacity:0;transform:translateX(-14px)}3%{opacity:1;transform:translateX(9px);filter:hue-rotate(80deg) saturate(2)}6%{opacity:.2;transform:translateX(-6px);clip-path:inset(0 0 55% 0)}9%{opacity:1;transform:translateX(4px);clip-path:inset(0)}12%{opacity:.5;transform:none}15%{opacity:1;filter:none}85%{opacity:1;transform:none;filter:none}88%{opacity:.35;transform:translateX(6px);filter:hue-rotate(-60deg)}91%{opacity:1;transform:translateX(-5px);clip-path:inset(0 0 50% 0)}94%{opacity:.3;transform:translateX(-10px);clip-path:inset(0)}97%{opacity:.8;transform:translateX(-14px);filter:contrast(1.5)}100%{opacity:0;transform:translateX(-18px);filter:none}}'
+"@media(prefers-reduced-motion:reduce){.m0w.show{animation:none}.m0t.on{animation:none;opacity:1}.m0t .dot{animation:none}}"

+'.m0{display:flex;align-items:center;justify-content:center;width:44px;height:44px;color:#f4ecdc;background:rgba(13,13,16,.38);backdrop-filter:blur(6px);-webkit-backdrop-filter:blur(6px);border:2px solid rgba(255,79,154,.55);border-radius:50%;padding:0;cursor:pointer;opacity:.75;transition:background .2s,opacity .2s,transform .2s,border-color .2s}'
+'.m0w:hover .m0,.m0w:focus-within .m0,.m0w.open .m0{opacity:1;background:rgba(13,13,16,.8);border-color:#ff4f9a}.m0:focus-visible{outline:2px solid #38e1ff;outline-offset:3px}'
+'.m0 svg{width:22px;height:22px;display:block;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}'
+'.m0 .w1,.m0 .w2{opacity:0}.m0 .x{opacity:1}.m0.on .w1,.m0.on .w2{opacity:1}.m0.on .x{opacity:0}'
+'.m0.on .w1{animation:m0w 1.4s ease-in-out infinite}.m0.on .w2{animation:m0w 1.4s ease-in-out infinite .35s}@keyframes m0w{0%,100%{opacity:.35}50%{opacity:1}}'
+'.m0.wait{animation:m0pulse 2.2s ease-in-out infinite;opacity:1}.m0.wait .w1{opacity:.5}@keyframes m0pulse{50%{box-shadow:0 0 0 7px rgba(255,79,154,.3)}}'
+'.m0p{position:absolute;left:0;bottom:100%;padding-bottom:10px;opacity:0;visibility:hidden;transform:translateY(6px);transition:opacity .2s,transform .2s,visibility .2s}'
+'.m0w:hover .m0p,.m0w:focus-within .m0p,.m0w.open .m0p{opacity:1;visibility:visible;transform:none}'
+'.m0c{width:min(280px,calc(100vw - 28px));display:grid;grid-template-columns:56px 1fr;gap:4px 12px;align-items:center;background:rgba(13,13,16,.94);border:2px solid #ff4f9a;border-radius:10px;padding:12px;box-shadow:4px 4px 0 #000;font:13px/1.35 system-ui,-apple-system,sans-serif;color:#e8e6e1}'
+'.m0c img{width:56px;height:56px;border-radius:6px;object-fit:cover;border:2px solid #000;grid-row:span 2}'
+'.m0c .t{font:400 22px/1 "Bangers","Impact",sans-serif;letter-spacing:.06em;color:#f4ecdc}.m0c .t a{color:inherit;text-decoration:none}.m0c .t a:hover{color:#38e1ff}.m0c .a{color:#9a98a6}.m0c .a a{color:#ff4f9a;text-decoration:none;border-bottom:1px solid #ff4f9a}.m0c .a a:hover{color:#38e1ff;border-color:#38e1ff}'
+'.m0c .vr{grid-column:1/-1;display:flex;align-items:center;gap:10px;margin-top:8px}.m0c .vr button{flex:none;font:400 15px/1 "Bangers","Impact",sans-serif;letter-spacing:.1em;text-transform:uppercase;color:#0d0d10;background:#f4ecdc;border:2px solid #000;border-radius:5px;padding:6px 10px 4px;cursor:pointer}.m0c .vr button:hover{background:#ff4f9a}'
+'.m0c input[type=range]{flex:1;min-width:0;accent-color:#ff4f9a;height:22px}.m0c .vp{flex:none;width:34px;text-align:right;color:#9a98a6;font-variant-numeric:tabular-nums}'
+'@media(prefers-reduced-motion:reduce){.m0.on .w1,.m0.on .w2,.m0.wait{animation:none}.m0,.m0p{transition:none}}';
var st=document.createElement('style');st.setAttribute('data-m0keep','');st.textContent=css;document.head.appendChild(st);
var w=document.createElement('div');w.className='m0w';w.setAttribute('data-m0keep','');
w.innerHTML='<div class="m0p"><div class="m0c"><img src="'+COVER+'" width="56" height="56" alt="" loading="lazy"><div><div class="t"><a href="'+LINK+'" target="_blank" rel="noopener">'+TITLE+'</a></div><div class="a">by <a href="'+LINK+'" target="_blank" rel="noopener">'+ARTIST+'</a></div></div><div class="vr"><button type="button" class="mu">Mute</button><input type="range" min="0" max="100" step="1" aria-label="Music volume"><span class="vp"></span></div></div></div>'
+'<div class="m0t" role="status" aria-live="polite"><span class="dot"></span><div><b>Incoming transmission</b><span class="np"></span><i class="hint"></i></div></div>'
+'<button type="button" class="m0"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 9.5v5h3.5L12 18.5v-13L7.5 9.5z" fill="currentColor"/><path class="w1" d="M15.5 9a4 4 0 0 1 0 6"/><path class="w2" d="M18 6.5a8 8 0 0 1 0 11"/><path class="x" d="M16 9.5l5 5M21 9.5l-5 5"/></svg></button>';
document.body.appendChild(w);
var tx=w.querySelector('.m0t'),txnp=tx.querySelector('.np'),txhint=tx.querySelector('.hint'),wready=false,announced=false;
var b=w.querySelector('.m0'),mu=w.querySelector('.mu'),rg=w.querySelector('input'),vp=w.querySelector('.vp');
var a=new Audio();a.loop=true;a.preload='none';a.src=SRC;a.volume=0;
var want=get(KEY)!=='off',playing=false,timer=null,waiting=false,silent=false;
rg.value=Math.round(vol*100);
function ui(){b.classList.toggle('on',playing);b.classList.toggle('wait',waiting);vp.textContent=Math.round(vol*100)+'%';mu.textContent=playing?'Mute':'Play';
 b.setAttribute('aria-label',silent?'Music is on and starts with your first tap or key press. Press to mute (M)':playing?'Music on: '+TITLE+' by '+ARTIST+'. Press to mute (M)':(waiting?'Music ready. Tap anywhere to start (M)':'Music off. Press to play (M)'));b.setAttribute('aria-pressed',playing?'true':'false')}
function fade(to,ms,done){clearInterval(timer);var from=a.volume,t0=performance.now();timer=setInterval(function(){var k=Math.min(1,(performance.now()-t0)/ms);a.volume=Math.max(0,Math.min(1,from+(to-from)*k));if(k>=1){clearInterval(timer);if(done)done()}},40)}
function start(){var t=parseFloat(get('m0t',1));if(t>0&&isFinite(t)&&!a.currentTime)try{a.currentTime=t}catch(e){}
 a.muted=false;var p=a.play();
 if(p&&p.then){p.then(function(){playing=true;waiting=false;silent=false;fade(vol,FADE);ui();media();annSoon()}).catch(function(){
  /* the browser blocks sound before a gesture: start silently (allowed) and unmute on the first tap, click or key */
  a.muted=true;a.volume=0;var p2=a.play();
  if(p2&&p2.then){p2.then(function(){playing=true;silent=true;waiting=true;ui();media();arm();sarm();annSoon()}).catch(function(){playing=false;silent=false;waiting=true;ui();arm()})}
  else{playing=false;waiting=true;ui();arm()}})}}
function stop(){fade(0,600,function(){a.pause();playing=false;ui()})}
var armed=false,EV=['pointerdown','keydown','touchend','click'];
function arm(){if(armed)return;armed=true;var go=function(){armed=false;sdisarm();EV.forEach(function(e){removeEventListener(e,go,true)});if(!want)return;if(silent){a.muted=false;silent=false;waiting=false;a.volume=0;fade(vol,FADE);ui()}else if(!playing)start()};EV.forEach(function(e){addEventListener(e,go,true)})}
var SE=['wheel','touchmove','scroll'],sarmed=false,stried=false;
function sdisarm(){if(!sarmed)return;sarmed=false;SE.forEach(function(e){removeEventListener(e,tryScroll,true)})}
function sarm(){if(sarmed||stried)return;sarmed=true;SE.forEach(function(e){addEventListener(e,tryScroll,{capture:true,passive:true})})}
/* Scroll is not a user gesture in every browser: try to unmute on the first scroll, and fall back to the first click if the browser refuses. */
function tryScroll(){sdisarm();stried=true;if(!silent||!want)return;a.muted=false;a.volume=0;var p=a.play();if(p&&p.catch)p.catch(function(){});
 setTimeout(function(){if(!want)return;if(!a.paused&&!a.muted){silent=false;waiting=false;fade(vol,FADE);ui()}else{a.muted=true;a.volume=0;silent=true;waiting=true;a.play().catch(function(){});ui()}},500)}
function mute(){want=false;set(KEY,'off');silent=false;waiting=false;stop()}
function unmute(){want=true;set(KEY,'on');start()}
function toggle(){if(playing)mute();else unmute()}
b.addEventListener('click',function(e){e.stopPropagation();if(coarse&&!w.classList.contains('open')&&playing){w.classList.add('open');return}if(coarse&&w.classList.contains('open')){w.classList.remove('open');return}toggle()});
mu.addEventListener('click',function(){toggle()});
rg.addEventListener('input',function(){vol=rg.value/100;set(VKEY,String(vol));if(playing){clearInterval(timer);a.volume=vol}ui()});
document.addEventListener('click',function(e){if(!w.contains(e.target))w.classList.remove('open')});
addEventListener('keydown',function(e){var t=e.target||{};if(e.key&&e.key.toLowerCase()==='m'&&!e.ctrlKey&&!e.metaKey&&!e.altKey&&!/^(input|textarea|select)$/i.test(t.tagName||'')&&!t.isContentEditable){toggle()}});
document.addEventListener('visibilitychange',function(){if(document.hidden){if(playing)a.pause()}else if(want&&playing){a.play().catch(function(){})}});
addEventListener('pagehide',function(){set('m0t',String(a.currentTime||0),1)});
function media(){if('mediaSession' in navigator){try{navigator.mediaSession.metadata=new MediaMetadata({title:TITLE,artist:ARTIST,album:TITLE});navigator.mediaSession.setActionHandler('pause',function(){if(playing)mute()});navigator.mediaSession.setActionHandler('play',function(){if(!playing)unmute()})}catch(e){}}}
function announce(){if(announced||!wready||!want)return;announced=true;if(get('m0tx',1)==='1')return;set('m0tx','1',1);
 txnp.textContent='Now playing · '+TITLE+' · '+ARTIST;txhint.textContent=silent?'Click or tap anywhere for sound':(playing?'':'Music ready · click anywhere to start');txhint.style.display=txhint.textContent?'block':'none';
 tx.classList.remove('on');void tx.offsetWidth;tx.classList.add('on');setTimeout(function(){tx.classList.remove('on')},6200)}
/* on the landing the title glitches first, so the music button waits a few seconds */
var LAND=!!document.querySelector('[data-m0land]');
function annSoon(){setTimeout(announce,Math.max(300,(LAND?7000:2000)-performance.now()))}
setTimeout(function(){w.classList.add('show');wready=true;if(playing||waiting)annSoon()},LAND?3000:1000);
window.M0Music={audio:a,state:function(){return{playing:playing,want:want,vol:vol,t:a.currentTime}}};
ui();
if(want){a.load();start()}
})();
