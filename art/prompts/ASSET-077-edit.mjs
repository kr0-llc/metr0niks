// ASSET-077 plate edits: node art/prompts/ASSET-077-edit.mjs <run> <src-run> <letters...>; sends art/drafts/ASSET-077/<src-run>/ASSET-077-<src-run>-<L>.jpg
// with the <L> block of art/prompts/ASSET-077-<run>.txt; writes art/drafts/ASSET-077/<run>/ASSET-077-<run>-<L>.jpg. Gemini image, 16:9, 2K.
import fs from 'node:fs';
import path from 'node:path';
import { generate, imagesOf, textOf, IMAGE_MODEL } from '../../tools/gemini/client.mjs';
const [run, src, ...letters] = process.argv.slice(2);
const root = path.resolve(path.dirname(new URL(import.meta.url).pathname), '../..');
const txt = fs.readFileSync(path.join(root, `art/prompts/ASSET-077-${run}.txt`), 'utf8');
const block = name => { const m = txt.match(new RegExp(`^${name} \\([^\\n]*:\\n([\\s\\S]*?)(?=\\n\\n[A-Z]|$)`, 'm')); return m ? m[1].trim() : ''; };
const out = path.join(root, `art/drafts/ASSET-077/${run}`); fs.mkdirSync(out, { recursive: true });
await Promise.all(letters.map(async L => {
  const p = block(L.toUpperCase()); if (!p) throw new Error('no block ' + L);
  const im0 = fs.readFileSync(path.join(root, `art/drafts/ASSET-077/${src}/ASSET-077-${src}-${L}.jpg`)).toString('base64');
  const r = await generate(IMAGE_MODEL, { contents: [{ role: 'user', parts: [{ inlineData: { mimeType: 'image/jpeg', data: im0 } }, { text: p }] }], generationConfig: { responseModalities: ['IMAGE', 'TEXT'], imageConfig: { aspectRatio: '16:9', imageSize: '2K' } } });
  const im = imagesOf(r)[0]; if (!im) { console.log(L, 'no image:', textOf(r).slice(0, 200)); return; }
  const f = path.join(out, `ASSET-077-${run}-${L}.jpg`); fs.writeFileSync(f, Buffer.from(im.data, 'base64')); console.log(path.relative(root, f), im.mimeType);
}));
