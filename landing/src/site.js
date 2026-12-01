(function(){
var $=function(s,r){return(r||document).querySelector(s)},$$=function(s,r){return[].slice.call((r||document).querySelectorAll(s))};
var mega=$('#mega'),aboutBtn=$('#aboutBtn'),drawer=$('#drawer'),burger=$('#burger'),pal=$('#pal'),q=$('#palq'),list=$('#pall'),lb=$('#lb');
function closeAll(){mega.classList.remove('open');aboutBtn.setAttribute('aria-expanded','false');drawer.classList.remove('open');burger.setAttribute('aria-expanded','false');pal.classList.remove('open')}
aboutBtn.addEventListener('click',function(e){e.stopPropagation();var o=!mega.classList.contains('open');closeAll();if(o){mega.classList.add('open');aboutBtn.setAttribute('aria-expanded','true')}});
document.addEventListener('click',function(e){if(!mega.contains(e.target)&&e.target!==aboutBtn){mega.classList.remove('open');aboutBtn.setAttribute('aria-expanded','false')}});
burger.addEventListener('click',function(){var o=!drawer.classList.contains('open');closeAll();if(o){drawer.classList.add('open');burger.setAttribute('aria-expanded','true')}});
// palette
var items=window.SITE_ITEMS||[],sel=0;
function renderPal(){var v=q.value.toLowerCase();var cur=items.filter(function(i){return!v||(i.t+' '+i.s).toLowerCase().indexOf(v)>-1}).slice(0,9);sel=0;list.innerHTML=cur.map(function(i,k){return'<li><a href="'+i.h+'" class="'+(k==0?'sel':'')+'">'+i.t+'<small>'+i.s+'</small></a></li>'}).join('')}
function openPal(){closeAll();pal.classList.add('open');q.value='';renderPal();setTimeout(function(){q.focus()},30)}
$('#palBtn').addEventListener('click',openPal);
pal.addEventListener('click',function(e){if(e.target===pal)closeAll()});
q.addEventListener('input',renderPal);
q.addEventListener('keydown',function(e){var as=$$('a',list);if(e.key==='ArrowDown'||e.key==='ArrowUp'){e.preventDefault();sel=(sel+(e.key==='ArrowDown'?1:-1)+as.length)%as.length;as.forEach(function(a,k){a.classList.toggle('sel',k==sel)})}if(e.key==='Enter'&&as[sel]){location.href=as[sel].getAttribute('href')}});
document.addEventListener('keydown',function(e){if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='k'){e.preventDefault();openPal()}if(e.key==='Escape')closeAll()});
// progress
var prog=$('#prog');window.addEventListener('scroll',function(){var h=document.documentElement;prog.style.width=(h.scrollTop/(h.scrollHeight-h.clientHeight||1)*100)+'%'},{passive:true});
// reveal
var io=new IntersectionObserver(function(es){es.forEach(function(e){if(e.isIntersecting){e.target.classList.add('in');io.unobserve(e.target)}})},{threshold:.06});
$$('.reveal').forEach(function(e){io.observe(e)});
// tilt
$$('.tile').forEach(function(t){t.addEventListener('pointermove',function(e){var r=t.getBoundingClientRect(),x=(e.clientX-r.left)/r.width,y=(e.clientY-r.top)/r.height;t.style.setProperty('--mx',x*100+'%');t.style.setProperty('--my',y*100+'%');t.style.transform='perspective(800px) rotateY('+((x-.5)*7)+'deg) rotateX('+((.5-y)*7)+'deg) translateY(-3px)'});t.addEventListener('pointerleave',function(){t.style.transform=''})});
// toc spy
var secs=$$('.sec'),links=$$('[data-sec]');
if(secs.length&&links.length){var so=new IntersectionObserver(function(es){es.forEach(function(e){if(e.isIntersecting){links.forEach(function(l){l.classList.toggle('on',l.dataset.sec===e.target.id)})}})},{rootMargin:'-20% 0px -65% 0px'});secs.forEach(function(s){so.observe(s)})}
// lightbox
$$('button.zoom').forEach(function(b){b.addEventListener('click',function(){var f=b.closest('figure'),c=f&&f.querySelector('figcaption');lb.querySelector('img').src=b.dataset.src;lb.querySelector('p').textContent=c?c.textContent:'';lb.showModal()})});
lb.addEventListener('click',function(){lb.close()});
// logo glitch: the whole page glitches 2-3 times when the logo is hovered, then stops
var logo=$('#logo'),busy=false,reduce=matchMedia('(prefers-reduced-motion: reduce)').matches;
function burst(){$$('main,.nav').forEach(function(e){e.classList.remove('pg');void e.offsetWidth;e.classList.add('pg')});logo.classList.remove('gl');void logo.offsetWidth;logo.classList.add('gl')}
logo.addEventListener('mouseenter',function(){if(busy||reduce)return;busy=true;var n=2+Math.floor(Math.random()*2),t=0;for(var i=0;i<n;i++){t+=350+Math.random()*1100;(function(d){setTimeout(burst,d)})(t)}setTimeout(function(){busy=false},t+500)});
})();
