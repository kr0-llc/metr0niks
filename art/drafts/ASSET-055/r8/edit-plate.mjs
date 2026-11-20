// ASSET-055 r8: Gemini image edit of an r4 plate, mech removed. node edit-plate.mjs <scene>
import fs from 'node:fs';
import { generate, imagesOf, textOf, IMAGE_MODEL } from '../../../../tools/gemini/client.mjs';
const scene = process.argv[2], dir = import.meta.dirname;
const prompt = fs.readFileSync(new URL('../../../prompts/ASSET-055-r8.txt', import.meta.url), 'utf8').match(/^EDIT:(.*)$/m)[1].trim();
const data = fs.readFileSync(`${dir}/../r4/plates/${scene}.jpg`).toString('base64');
const r = await generate(IMAGE_MODEL, { contents: [{ role: 'user', parts: [{ inlineData: { mimeType: 'image/jpeg', data } }, { text: prompt }] }], generationConfig: { responseModalities: ['IMAGE', 'TEXT'], imageConfig: { aspectRatio: '16:9' } } });
const im = imagesOf(r)[0];
if (!im) { console.error('no image', textOf(r)); process.exit(1); }
fs.writeFileSync(`${dir}/plates/${scene}-raw.png`, Buffer.from(im.data, 'base64'));
console.log('ok', scene);
