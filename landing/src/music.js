/* Music: opt-in, never autoplays, fades in and out, remembers the choice, pauses when the tab is hidden. */
(function(){
var SRC=window.M0_MUSIC_SRC||'/metr0niks/assets/music/finder-keeps.mp3',KEY='m0music',VOL=.3,TITLE='Finder Keeps',ARTIST='My Love Mhz';
function get(k,s){try{return(s?sessionStorage:localStorage).getItem(k)}catch(e){return null}}
function set(k,v,s){try{(s?sessionStorage:localStorage).setItem(k,v)}catch(e){}}
var css='.m0{position:fixed;left:max(14px,env(safe-area-inset-left,0px));bottom:max(14px,env(safe-area-inset-bottom,0px));z-index:80;display:flex;align-items:center;gap:10px;width:44px;height:44px;justify-content:center;color:#f4ecdc;background:rgba(13,13,16,.38);backdrop-filter:blur(6px);-webkit-backdrop-filter:blur(6px);border:2px solid rgba(255,79,154,.55);border-radius:50%;padding:0;cursor:pointer;opacity:.75;transition:background .2s,opacity .2s,transform .2s,border-color .2s}'
+'.m0:hover,.m0:focus-visible{opacity:1;background:rgba(13,13,16,.8);border-color:#ff4f9a;outline:0;transform:scale(1.06)}'
+'.m0 svg{width:22px;height:22px;display:block;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}'
+'.m0 .w1,.m0 .w2{opacity:0}.m0 .x{opacity:1}.m0.on .w1,.m0.on .w2{opacity:1}.m0.on .x{opacity:0}'
+'.m0.on .w1{animation:m0w 1.4s ease-in-out infinite}.m0.on .w2{animation:m0w 1.4s ease-in-out infinite .35s}'
+'@keyframes m0w{0%,100%{opacity:.35}50%{opacity:1}}'
+'.m0 .tx{position:absolute;left:54px;top:50%;transform:translateY(-50%);white-space:nowrap;font:12.5px system-ui,sans-serif;color:#f4ecdc;background:rgba(13,13,16,.88);border:1px solid rgba(255,79,154,.5);border-radius:6px;padding:6px 10px;opacity:0;pointer-events:none;transition:opacity .2s}'
+'.m0:hover .tx,.m0:focus-visible .tx,.m0.nudge .tx{opacity:1}'
+'.m0.nudge{animation:m0pulse 2s ease-in-out 2;opacity:1}@keyframes m0pulse{50%{box-shadow:0 0 0 7px rgba(255,79,154,.3)}}'
+'@media(prefers-reduced-motion:reduce){.m0.on .w1,.m0.on .w2{animation:none}.m0.nudge{animation:none}.m0{transition:none}}';
var st=document.createElement('style');st.textContent=css;document.head.appendChild(st);
var b=document.createElement('button');b.type='button';b.className='m0';b.innerHTML='<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 9.5v5h3.5L12 18.5v-13L7.5 9.5z" fill="currentColor"/><path class="w1" d="M15.5 9a4 4 0 0 1 0 6"/><path class="w2" d="M18 6.5a8 8 0 0 1 0 11"/><path class="x" d="M16 9.5l5 5M21 9.5l-5 5"/></svg><span class="tx"></span>';
document.body.appendChild(b);
var tx=b.querySelector('.tx');
var a=new Audio();a.loop=true;a.preload='none';a.src=SRC;a.volume=0;
var want=get(KEY)==='on',playing=false,timer=null;
function ui(){b.classList.toggle('on',playing);b.setAttribute('aria-pressed',playing?'true':'false');b.setAttribute('aria-label',playing?'Music on: '+TITLE+' by '+ARTIST+'. Press to mute (M)':'Music off. Press to play '+TITLE+' by '+ARTIST+' (M)');tx.textContent=playing?'Music on · '+TITLE+' · '+ARTIST+' · M to mute':(want?'Tap for music · '+TITLE:'Music off · M to play')}
function fade(to,ms,done){clearInterval(timer);var from=a.volume,t0=performance.now();timer=setInterval(function(){var k=Math.min(1,(performance.now()-t0)/ms);a.volume=Math.max(0,Math.min(1,from+(to-from)*k));if(k>=1){clearInterval(timer);if(done)done()}},40)}
function start(){var t=parseFloat(get('m0t',1));if(t>0&&isFinite(t)&&a.readyState>0)try{a.currentTime=t}catch(e){}
 var p=a.play();if(p&&p.then){p.then(function(){playing=true;fade(VOL,1500);ui();media()}).catch(function(){playing=false;ui();arm()})}}
function stop(){fade(0,500,function(){a.pause();playing=false;ui()})}
var armed=false;function arm(){if(armed)return;armed=true;var go=function(){armed=false;['pointerdown','keydown','touchend'].forEach(function(e){removeEventListener(e,go,true)});if(want&&!playing)start()};['pointerdown','keydown','touchend'].forEach(function(e){addEventListener(e,go,true)})}
function toggle(){if(playing){want=false;set(KEY,'off');stop()}else{want=true;set(KEY,'on');start()}b.classList.remove('nudge')}
b.addEventListener('click',toggle);
addEventListener('keydown',function(e){if(e.key&&e.key.toLowerCase()==='m'&&!e.ctrlKey&&!e.metaKey&&!e.altKey&&!/^(input|textarea|select)$/i.test((e.target.tagName||''))&&!e.target.isContentEditable){toggle()}});
document.addEventListener('visibilitychange',function(){if(document.hidden){if(playing){a.pause()}}else if(want&&playing){a.play().catch(function(){})}});
addEventListener('pagehide',function(){set('m0t',String(a.currentTime||0),1)});
function media(){if('mediaSession' in navigator){try{navigator.mediaSession.metadata=new MediaMetadata({title:TITLE,artist:ARTIST,album:'Finder Keeps'});navigator.mediaSession.setActionHandler('pause',function(){if(playing)toggle()});navigator.mediaSession.setActionHandler('play',function(){if(!playing)toggle()})}catch(e){}}}
ui();
if(want){a.load();start()}else if(get(KEY)===null){setTimeout(function(){if(!playing&&get(KEY)===null){b.classList.add('nudge');setTimeout(function(){b.classList.remove('nudge')},4500)}},3500)}
})();
