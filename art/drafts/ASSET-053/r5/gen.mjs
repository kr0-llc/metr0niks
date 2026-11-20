// ASSET-053 r5: pose variants of the five canon drop-splash panels (Gemini image edit, scene unchanged).
// usage: node gen.mjs <scene> <poseKey>   (reads art/prompts/ASSET-053-r5.txt for BASE + POSES)
import fs from 'node:fs';
import path from 'node:path';
import { generate, imagesOf, textOf, IMAGE_MODEL } from '../../../../tools/gemini/client.mjs';
const ROOT = path.resolve(import.meta.dirname, '../../../..');
const [scene, pose] = process.argv.slice(2);
const prompts = fs.readFileSync(path.join(ROOT, 'art/prompts/ASSET-053-r5.txt'), 'utf8');
const BASE = prompts.match(/^BASE:\n([\s\S]*?)\n\nPOSES:/m)[1].trim();
const line = prompts.split('\n').find(l => l.startsWith(`${scene}.${pose}:`));
if (!line) throw new Error('no pose line ' + scene + '.' + pose);
const b64 = f => fs.readFileSync(path.join(ROOT, f)).toString('base64');
const canon = `art/ui/canon/drop-splash-${scene}-v1.jpeg`;
const req = { contents: [{ role: 'user', parts: [
  { inlineData: { mimeType: 'image/jpeg', data: b64(canon) } },
  { inlineData: { mimeType: 'image/jpeg', data: b64('art/characters/breaker/canon/turnaround-v1.jpg') } },
  { text: BASE + '\n\nNEW POSE: ' + line.slice(line.indexOf(':') + 1).trim() }] }],
  generationConfig: { responseModalities: ['IMAGE', 'TEXT'], imageConfig: { aspectRatio: '16:9', imageSize: '2K' } } };
const r = await generate(IMAGE_MODEL, req);
const imgs = imagesOf(r);
if (!imgs.length) { console.log('no image', textOf(r).slice(0, 200)); process.exit(1); }
const f = path.join(import.meta.dirname, `ASSET-053-r5-${scene}-${pose}.${imgs[0].mimeType.split('/')[1] === 'jpeg' ? 'jpeg' : 'png'}`);
fs.writeFileSync(f, Buffer.from(imgs[0].data, 'base64')); console.log(f);
