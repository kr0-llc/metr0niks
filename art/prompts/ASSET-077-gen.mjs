// ASSET-077 plates: node art/prompts/ASSET-077-gen.mjs <run> <scene letters...>   e.g. r1 a b c
// Reads art/prompts/ASSET-077-<run>.txt (STYLE: block + one block per letter), sends the canon title garage plate as a style reference,
// writes art/drafts/ASSET-077/<run>/ASSET-077-<run>-<letter>.png. Gemini image, 16:9, 2K. One call per scene (about 20 CU-equivalent each).
import fs from 'node:fs';
import path from 'node:path';
import { generate, imagesOf, textOf, IMAGE_MODEL } from '../../tools/gemini/client.mjs';
const [run, ...letters] = process.argv.slice(2);
const root = path.resolve(path.dirname(new URL(import.meta.url).pathname), '../..');
const ID = process.env.ASSET || 'ASSET-077';   // ASSET=ASSET-083 PROMPT=art/prompts/ASSET-083-084-r1.txt for the other Unknown stop scenes
const txt = fs.readFileSync(path.join(root, process.env.PROMPT || `art/prompts/ASSET-077-${run}.txt`), 'utf8');
const block = name => { const m = txt.match(new RegExp(`^${name}[^\\n]*:\\n([\\s\\S]*?)(?=\\n\\n[A-Z]|$)`, 'm')); return m ? m[1].trim() : ''; };
const style = block('STYLE');
const ref = process.env.REF || 'art/ui/canon/title-garage-plate-v1.jpeg';
const refPart = { inlineData: { mimeType: 'image/jpeg', data: fs.readFileSync(path.join(root, ref)).toString('base64') } };
const out = path.join(root, `art/drafts/${ID}/${run}`); fs.mkdirSync(out, { recursive: true });
await Promise.all(letters.map(async L => {
  const scene = block(L.toUpperCase());
  if (!scene) throw new Error('no scene ' + L);
  const req = { contents: [{ role: 'user', parts: [refPart, { text: `${style}\n\n${scene}` }] }], generationConfig: { responseModalities: ['IMAGE', 'TEXT'], imageConfig: { aspectRatio: '16:9', imageSize: '2K' } } };
  const r = await generate(IMAGE_MODEL, req);
  const im = imagesOf(r)[0];
  if (!im) { console.log(L, 'no image:', textOf(r).slice(0, 200)); return; }
  const f = path.join(out, `${ID}-${run}-${L}.${im.mimeType.split('/')[1] === 'jpeg' ? 'jpg' : 'png'}`);
  fs.writeFileSync(f, Buffer.from(im.data, 'base64')); console.log(path.relative(root, f));
}));
