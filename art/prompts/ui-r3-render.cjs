// Renders art/prompts/ASSET-069-068-r1-mockups.html: one 1920x1080 JPG per .f frame into art/drafts/<ASSET>/r1/.
// Usage: node art/prompts/ui-r3-render.cjs [playwright-core path] [only-id-substring] [html file, default the r1 page]
const path=require('path'),fs=require('fs');
const pwPath=process.argv[2]||'playwright';
const only=process.argv[3]||'';
const pw=require(pwPath);
(async()=>{
  const b=await pw.chromium.launch({executablePath:fs.existsSync('/usr/bin/google-chrome')?'/usr/bin/google-chrome':undefined});
  const p=await b.newPage({viewport:{width:1920,height:1080},deviceScaleFactor:1});
  const html=path.join(__dirname,process.argv[4]||'ASSET-069-068-r1-mockups.html');
  await p.goto('file://'+html);await p.evaluate(()=>document.fonts.ready);await p.waitForTimeout(800);
  const ids=await p.$$eval('.f',els=>els.map(e=>e.id));
  for(const id of ids){ if(only&&!id.includes(only))continue;
    const asset=id.slice(0,9);const run=(id.match(/-(r\d+)-/)||[,'r1'])[1];const dir=path.join(__dirname,'..','drafts',asset,run);fs.mkdirSync(dir,{recursive:true});
    const el=await p.$('#'+id);await el.screenshot({path:path.join(dir,id+'.jpg'),type:'jpeg',quality:88});console.log(id);}
  await b.close();})().catch(e=>{console.error(e);process.exit(1)});
