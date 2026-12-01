(function(){
const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
const esc=s=>String(s).replace(/[&<>"]/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]));
const at=(y,w,hh)=>`style="top:${520-y}px;width:${w}px;height:${hh}px"`,atY=y=>`style="top:${520-y}px"`;
const A='/metr0niks/assets/making/';
function panel(d){let c=d.title==='CHAPEL'?0:0,up=0;
 let h=`<div class="gp"><div class="t" ${atY(470)}>${esc(d.title)}</div><div class="s" ${atY(418)}>${esc(d.sub)}</div><div class="r" ${atY(372)}>${esc(d.route)}</div><div class="p" ${atY(300)}>${esc(d.prompt)}</div>
 <div class="b card" ${at(163,700,100)}><b>GENERIC OPTION 1</b><i>What this choice does, in one line.</i></div>
 <div class="b card" ${at(59,700,100)}><b>GENERIC OPTION 2</b><i>What this choice does, in one line.</i></div>
 <div class="b card" ${at(-82,420,50)}><b style="font-weight:400;font-size:25px">WALK ON</b></div>
 <div class="ln" ${atY(-120)}>Checkpoint saved here.&nbsp;&nbsp; Bank 240 scrap</div>
 <div class="bar" ${at(-165,620,46)}><i></i><span><span>ARMOUR</span><span>60 / 100</span></span></div>`;
 if(d.repair)h+=`<div class="b dark" ${at(-252,460,60)}>${esc(d.repair)}</div>`;
 h+=`<div class="b pink" ${at(-388,560,84)}>${esc(d.cont)}</div><div class="b dark" ${at(-454,560,44)}><span style="font-size:21px">QUIT HERE (the op resumes at this stop)</span></div></div>`;return h}
document.querySelectorAll('.scene').forEach(sc=>{
 const d=sc.dataset,clips=d.clips.split(','),cv=sc.querySelector('.cv');
 const post=n=>A+'ui-'+(n==='stop-defector'?'defector':n==='stop-bazaar'?'bazaar':n.replace('chapel-','chapel-'))+'.webp';
 const vurl=n=>A+'scenes/'+(n.startsWith('chapel')?'stop-'+n:n)+'.mp4';
 cv.innerHTML=`<img class="bg" alt="" src="${post(clips[0])}"><video muted loop playsinline preload="none" poster="${post(clips[0])}" src="${vurl(clips[0])}"></video><div class="dim"></div><div class="veil"></div><div class="rev"><span>?</span></div>`;
 const video=cv.querySelector('video'),img=cv.querySelector('img.bg');
 const cycle=[];
 let timers=[],n=0,started=false;const later=(ms,f)=>timers.push(setTimeout(f,reduced?0:ms));
 function layout(){const W=1920,H=1080;cv.style.width=W+'px';cv.style.height=H+'px';cv.style.transform=`scale(${sc.clientWidth/W})`;}
 function play(){timers.forEach(clearTimeout);timers.forEach(clearInterval);timers=[];sc.classList.remove('go','on');cycle.forEach(c=>c.classList.remove('hi'));void sc.offsetWidth;sc.classList.add('go');
  
  }
 new ResizeObserver(layout).observe(sc);layout();sc.addEventListener('click',play);
 const btn=sc.nextElementSibling&&sc.nextElementSibling.querySelector('.art');
 if(btn)btn.addEventListener('click',()=>{n=(n+1)%clips.length;img.src=post(clips[n]);video.poster=img.src;video.src=vurl(clips[n]);video.play().catch(()=>{});play()});
 new IntersectionObserver(es=>es.forEach(e=>{if(e.isIntersecting){if(!reduced)video.play().catch(()=>{});if(!started){started=true;play()}}else video.pause()}),{threshold:.35}).observe(sc);
});})();