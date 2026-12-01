(function(){
var sel=0,boundGlobal=false;
function q(s,r){return(r||document).querySelector(s)}
function qa(s,r){return[].slice.call((r||document).querySelectorAll(s))}
function closeAll(){var m=q('#mega'),ab=q('#aboutBtn'),dr=q('#drawer'),bu=q('#burger'),pal=q('#pal');if(m)m.classList.remove('open');if(ab)ab.setAttribute('aria-expanded','false');if(dr)dr.classList.remove('open');if(bu)bu.setAttribute('aria-expanded','false');if(pal)pal.classList.remove('open')}
function renderPal(){var qq=q('#palq'),list=q('#pall');if(!qq||!list)return;var items=window.SITE_ITEMS||[],v=qq.value.toLowerCase();var cur=items.filter(function(i){return!v||(i.t+' '+i.s).toLowerCase().indexOf(v)>-1}).slice(0,9);sel=0;list.innerHTML=cur.map(function(i,k){return'<li><a href="'+i.h+'" class="'+(k==0?'sel':'')+'">'+i.t+'<small>'+i.s+'</small></a></li>'}).join('')}
function openPal(){var pal=q('#pal'),qq=q('#palq');if(!pal)return;closeAll();pal.classList.add('open');qq.value='';renderPal();setTimeout(function(){qq.focus()},30)}
function globals(){if(boundGlobal)return;boundGlobal=true;
 document.addEventListener('click',function(e){var m=q('#mega'),ab=q('#aboutBtn');if(m&&ab&&!m.contains(e.target)&&e.target!==ab){m.classList.remove('open');ab.setAttribute('aria-expanded','false')}});
 document.addEventListener('keydown',function(e){if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='k'&&q('#pal')){e.preventDefault();openPal()}if(e.key==='Escape')closeAll()});
 addEventListener('scroll',function(){var p=q('#prog');if(!p)return;var h=document.documentElement;p.style.width=(h.scrollTop/(h.scrollHeight-h.clientHeight||1)*100)+'%'},{passive:true})}
function page(){
 globals();if(!q('#nav'))return;
 var mega=q('#mega'),aboutBtn=q('#aboutBtn'),drawer=q('#drawer'),burger=q('#burger'),pal=q('#pal'),qq=q('#palq'),list=q('#pall'),lb=q('#lb');
 aboutBtn.addEventListener('click',function(e){e.stopPropagation();var o=!mega.classList.contains('open');closeAll();if(o){mega.classList.add('open');aboutBtn.setAttribute('aria-expanded','true')}});
 burger.addEventListener('click',function(){var o=!drawer.classList.contains('open');closeAll();if(o){drawer.classList.add('open');burger.setAttribute('aria-expanded','true')}});
 q('#palBtn').addEventListener('click',openPal);
 pal.addEventListener('click',function(e){if(e.target===pal)closeAll()});
 qq.addEventListener('input',renderPal);
 qq.addEventListener('keydown',function(e){var as=qa('a',list);if(e.key==='ArrowDown'||e.key==='ArrowUp'){e.preventDefault();sel=(sel+(e.key==='ArrowDown'?1:-1)+as.length)%as.length;as.forEach(function(a,k){a.classList.toggle('sel',k==sel)})}if(e.key==='Enter'&&as[sel]){as[sel].click()}});
 var io=new IntersectionObserver(function(es){es.forEach(function(e){if(e.isIntersecting){e.target.classList.add('in');io.unobserve(e.target)}})},{threshold:.06});
 qa('.reveal').forEach(function(e){io.observe(e)});
 qa('.tile').forEach(function(t){t.addEventListener('pointermove',function(e){var r=t.getBoundingClientRect(),x=(e.clientX-r.left)/r.width,y=(e.clientY-r.top)/r.height;t.style.setProperty('--mx',x*100+'%');t.style.setProperty('--my',y*100+'%');t.style.transform='perspective(800px) rotateY('+((x-.5)*7)+'deg) rotateX('+((.5-y)*7)+'deg) translateY(-3px)'});t.addEventListener('pointerleave',function(){t.style.transform=''})});
 var secs=qa('.sec'),links=qa('[data-sec]');
 if(secs.length&&links.length){var so=new IntersectionObserver(function(es){es.forEach(function(e){if(e.isIntersecting){links.forEach(function(l){l.classList.toggle('on',l.dataset.sec===e.target.id)})}})},{rootMargin:'-20% 0px -65% 0px'});secs.forEach(function(s){so.observe(s)})}
 qa('button.zoom').forEach(function(b){b.addEventListener('click',function(){var f=b.closest('figure'),c=f&&f.querySelector('figcaption');lb.querySelector('img').src=b.dataset.src;lb.querySelector('p').textContent=c?c.textContent:'';lb.showModal()})});
 lb.addEventListener('click',function(){lb.close()});
 var logo=q('#logo'),busy=false,reduce=matchMedia('(prefers-reduced-motion: reduce)').matches;
 function burst(){qa('main,.nav').forEach(function(e){e.classList.remove('pg');void e.offsetWidth;e.classList.add('pg')});logo.classList.remove('gl');void logo.offsetWidth;logo.classList.add('gl')}
 logo.addEventListener('mouseenter',function(){if(busy||reduce)return;busy=true;var n=2+Math.floor(Math.random()*2),t=0;for(var i=0;i<n;i++){t+=350+Math.random()*1100;(function(d){setTimeout(burst,d)})(t)}setTimeout(function(){busy=false},t+500)});
 var p=q('#prog');if(p){var h=document.documentElement;p.style.width=(h.scrollTop/(h.scrollHeight-h.clientHeight||1)*100)+'%'}
}
window.M0Page=page;
page();
})();
