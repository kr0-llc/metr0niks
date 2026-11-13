const {chromium}=require('playwright');(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-webgl','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:1600,height:800}});p.on('pageerror',e=>console.log('ERR',e.message));
const params=process.argv[2]||'{}';await p.goto('http://localhost:8765/asm2.html#'+encodeURIComponent(params));await p.waitForFunction('window.done',null,{timeout:90000});
require('fs').writeFileSync('/tmp/claude-0/r/v2/asm-out.json',JSON.stringify(await p.evaluate('window.OUT'),null,1));
await p.evaluate('overview()');await p.locator('canvas').screenshot({path:'/tmp/claude-0/r/v2/asm-over.png'});
const o=await p.evaluate('window.OUT');await p.evaluate(`close4([${JSON.stringify(o.jp.shR)},${JSON.stringify(o.jp.elbow)},${JSON.stringify(o.jp.shL)},${JSON.stringify(o.jp.kneeR)}],0.22)`);await p.locator('canvas').screenshot({path:'/tmp/claude-0/r/v2/asm-close.png'});
await p.evaluate(`close4([${JSON.stringify(o.jp.hipR)},${JSON.stringify(o.jp.hipL)},${JSON.stringify(o.jp.kneeL)},${JSON.stringify(o.jp.kneeR)}],0.2)`);await p.locator('canvas').screenshot({path:'/tmp/claude-0/r/v2/asm-close2.png'});

const J=[['shoulder R',['torso','super-upper-arm'],o.jp.shR,-1],['elbow R',['super-upper-arm','super-forearm'],o.jp.elbow,-1],['shoulder L',['torso','small-arm'],o.jp.shL,1],['hip R',['torso','thigh'],o.jp.hipR,-1],['hip L',['torso','thigh_m'],o.jp.hipL,1],['knee R',['thigh','shin'],o.jp.kneeR,-1],['knee L',['thigh_m','shin_m'],o.jp.kneeL,1]];
let i=0;for(const [lab,names,pt,side] of J){ try{await p.evaluate(([n,pt,side])=>{window.pair(n,pt,0.2,[[0,0,0,0],[400,0,side*Math.PI/2,0],[800,0,Math.PI,0],[1200,0,side*Math.PI/4,-0.6]]);},[names,pt,side]);}catch(e){console.log('E',e.message)}
 await p.screenshot({path:`/tmp/claude-0/r/v2/pair-${i++}.png`,clip:{x:0,y:400,width:1600,height:400}});}
await b.close();})();
