// Captures ASSET-068-r1-loops.html scenes as 8 s loops (15 fps, 960x540) and joins them with ffmpeg into art/drafts/ASSET-068/r1/.
// Usage: node art/prompts/ui-r3-loops.cjs <playwright-core path> <scratch dir> [run, default r1]
const path=require('path'),fs=require('fs'),{execFileSync}=require('child_process');
const pw=require(process.argv[2]||'playwright');const tmp=process.argv[3];const run=process.argv[4]||'r1';
(async()=>{const b=await pw.chromium.launch({executablePath:'/usr/bin/google-chrome'});
 for(const sc of (process.argv[5]||'diorama,chopshop,market,stacks').split(',')){
  const p=await b.newPage({viewport:{width:960,height:540},deviceScaleFactor:1});
  await p.goto('file://'+path.join(__dirname,`ASSET-068-${run}-loops.html`)+'#'+sc);await p.waitForTimeout(800);
  const d=path.join(tmp,run,sc);fs.mkdirSync(d,{recursive:true});
  for(let f=0;f<120;f++){await p.evaluate(t=>document.getAnimations().forEach(a=>{a.pause();a.currentTime=t}),f*1000/15);
   await p.screenshot({path:path.join(d,String(f).padStart(3,'0')+'.jpg'),type:'jpeg',quality:90});}
  await p.close();
  const out=path.join(__dirname,'..','drafts','ASSET-068',run,`ASSET-068-${run}-loop-${sc}.mp4`);
  execFileSync('ffmpeg',['-y','-loglevel','error','-framerate','15','-i',path.join(d,'%03d.jpg'),'-c:v','libx264','-pix_fmt','yuv420p','-crf','26',out]);console.log(out);}
 await b.close();})().catch(e=>{console.error(e);process.exit(1)});
