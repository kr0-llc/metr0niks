/* Soft navigation: swaps the page in place so the music widget (and its audio) never reloads. Falls back to a normal load on any error. */
(function(){
if(window.__m0nav||!window.fetch||!history.pushState||!window.DOMParser)return;window.__m0nav=true;
var BASE='/metr0niks',cache={},navId=0;
var st=document.createElement('style');st.setAttribute('data-m0keep','');st.textContent='@keyframes m0in{from{opacity:0;transform:translateY(8px)}to{opacity:1;transform:none}}body.m0in>main,body.m0in>section{animation:m0in .3s ease-out both}@media(prefers-reduced-motion:reduce){body.m0in>main,body.m0in>section{animation:none!important}}';document.head.appendChild(st);
function ok(a,e){if(e.defaultPrevented||e.button||e.metaKey||e.ctrlKey||e.shiftKey||e.altKey)return false;if(a.target&&a.target!=='_self')return false;if(a.hasAttribute('download')||a.getAttribute('rel')==='external')return false;var u;try{u=new URL(a.href,location.href)}catch(x){return false}
 if(u.origin!==location.origin||u.pathname.indexOf(BASE)!==0)return false;if(/\.[a-z0-9]{2,5}$/i.test(u.pathname)&&!/\.html$/i.test(u.pathname))return false;if(u.pathname===location.pathname&&u.search===location.search)return false;return true}
function load(url){if(cache[url])return cache[url];var p=fetch(url,{credentials:'same-origin'}).then(function(r){if(!r.ok||(r.headers.get('content-type')||'').indexOf('text/html')<0)throw new Error('bad');return r.text().then(function(t){return{url:r.url,doc:new DOMParser().parseFromString(t,'text/html')}})});cache[url]=p;p.catch(function(){delete cache[url]});return p}
function managed(root){return[].slice.call(root.querySelectorAll('link[rel=stylesheet],style')).filter(function(n){return!n.hasAttribute('data-m0keep')})}
function sig(n){return n.tagName==='LINK'?'L'+n.getAttribute('href'):'S'+n.textContent}
function swapHead(doc){var cur=managed(document.head),want=managed(doc.head),have={},waits=[];cur.forEach(function(n){have[sig(n)]=n});var keep={};
 want.forEach(function(n){var s=sig(n);keep[s]=1;if(!have[s]){var c=document.importNode(n,true);if(c.tagName==='LINK'){waits.push(new Promise(function(res){c.onload=c.onerror=res}))}document.head.appendChild(c)}});
 document.title=doc.title;var d=doc.querySelector('meta[name=description]'),cd=document.querySelector('meta[name=description]');if(d&&cd)cd.setAttribute('content',d.getAttribute('content'));
 return Promise.all(waits).then(function(){cur.forEach(function(n){if(!keep[sig(n)])n.parentNode.removeChild(n)})})}
function runScripts(list){return list.reduce(function(p,s){return p.then(function(){return new Promise(function(res){var src=s.getAttribute('src');
 if(src){var base=src.split('?')[0],always=/stops\.js$/.test(base);if(!always&&document.querySelector('script[src^="'+base+'"]')){res();return}var n=document.createElement('script');n.src=src;n.async=false;n.onload=n.onerror=function(){res()};document.body.appendChild(n)}
 else{var n2=document.createElement('script');n2.textContent=s.textContent;document.body.appendChild(n2);res()}})})},Promise.resolve())}
function swapBody(doc){var keepEl=[].slice.call(document.body.children).filter(function(n){return n.hasAttribute('data-m0keep')}),anchor=keepEl[0]||null;
 [].slice.call(document.body.childNodes).forEach(function(n){if(!(n.nodeType===1&&n.hasAttribute('data-m0keep')))document.body.removeChild(n)});
 var scripts=[];[].slice.call(doc.body.childNodes).forEach(function(n){if(n.nodeType===1&&n.tagName==='SCRIPT'){scripts.push(n);return}document.body.insertBefore(document.importNode(n,true),anchor)});
 document.body.classList.remove('m0in');void document.body.offsetWidth;document.body.classList.add('m0in');
 var had=!!window.M0Page;return runScripts(scripts).then(function(){if(had&&window.M0Page)window.M0Page()})}
function go(url,push,hash){var id=++navId;return load(url).then(function(r){if(id!==navId)return;delete cache[url];return swapHead(r.doc).then(function(){return swapBody(r.doc)}).then(function(){var u=new URL(r.url);if(push)history.pushState({m0:1},'',u.pathname+u.search+(hash||''));if(hash&&document.querySelector(hash))document.querySelector(hash).scrollIntoView();else scrollTo(0,0)})}).catch(function(){location.href=url})}
document.addEventListener('click',function(e){var a=e.target.closest&&e.target.closest('a[href]');if(!a||!ok(a,e))return;e.preventDefault();var u=new URL(a.href,location.href);go(u.pathname+u.search,true,u.hash)});
document.addEventListener('pointerover',function(e){var a=e.target.closest&&e.target.closest('a[href]');if(!a||!ok(a,{}))return;var u=new URL(a.href,location.href);load(u.pathname+u.search).catch(function(){})},{passive:true});
addEventListener('popstate',function(){go(location.pathname+location.search,false,location.hash)});
try{history.replaceState({m0:1},'',location.href)}catch(e){}
})();
