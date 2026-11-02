// npm run art:gemini -- --spec ASSET-NNN [--run 1] [--n 2] [--dry-run] [--model m]
// Generates concept drafts from an art spec with a Gemini image model.
// Reads the spec's Prompt section plus the art bible's palette and "Never" lines, attaches the
// spec's reference_images, and saves results to art/drafts/<id>/r<n>/. Prints the Runs row to paste.
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, splitFrontMatter } from '../rag/lib.mjs';
import { IMAGE_MODEL, generate, imagesOf, textOf } from './client.mjs';

export function findSpec(id, root = ROOT) {
  const dir = path.join(root, 'art/specs');
  const f = fs.readdirSync(dir).find(n => n.startsWith(`${id}-`) && n.endsWith('.md'));
  if (!f) throw new Error(`no spec art/specs/${id}-*.md`);
  const { fm, body } = splitFrontMatter(fs.readFileSync(path.join(dir, f), 'utf8').replace(/\r\n/g, '\n'));
  return { file: `art/specs/${f}`, fm, body };
}

export function section(body, name) {
  const m = body.match(new RegExp(`^## ${name}\\s*\\n([\\s\\S]*?)(?=^## |$(?![\\s\\S]))`, 'm'));
  return m ? m[1].trim() : '';
}

export function buildPrompt(spec, bible) {
  let prompt = section(spec.body, 'Prompt');
  const file = prompt.match(/^art\/prompts\/\S+\.txt$/m);
  if (file && fs.existsSync(path.join(ROOT, file[0]))) prompt = fs.readFileSync(path.join(ROOT, file[0]), 'utf8').trim();
  const palette = section(bible, 'Palette'), never = section(bible, 'Never');
  return `${prompt}\n\nStyle: ${section(bible, 'Style: Grime Micro').replace(/\n- /g, ' ')}\nPalette:\n${palette}\nNever: ${never}\nNo text, letters or logos anywhere in the image.`;
}

const MIME = { '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.webp': 'image/webp' };

async function main() {
  const a = process.argv.slice(2), opt = (n, d) => { const i = a.indexOf(n); return i >= 0 ? a[i + 1] : d; };
  const id = opt('--spec'), run = Number(opt('--run', 1)), n = Math.min(Number(opt('--n', 2)), 4), model = opt('--model', IMAGE_MODEL);
  if (!id) { console.error('usage: npm run art:gemini -- --spec ASSET-NNN [--run 1] [--n 2] [--dry-run]'); process.exit(2); }
  const spec = findSpec(id), bible = fs.readFileSync(path.join(ROOT, 'art/bible.md'), 'utf8');
  const prompt = buildPrompt(spec, bible);
  const refs = (spec.fm.reference_images || []).map(r => ({ inlineData: { mimeType: MIME[path.extname(r)] || 'image/png', data: fs.readFileSync(path.join(ROOT, r)).toString('base64') } }));
  const req = { contents: [{ role: 'user', parts: [...refs, { text: prompt }] }], generationConfig: { responseModalities: ['IMAGE', 'TEXT'] } };
  if (a.includes('--dry-run')) { console.log(JSON.stringify({ model, spec: spec.file, refs: spec.fm.reference_images || [], prompt }, null, 2)); return; }
  const out = path.join(ROOT, 'art/drafts', id, `r${run}`);
  if (fs.existsSync(out)) { console.error(`${path.relative(ROOT, out)} exists; use --run ${run + 1}`); process.exit(2); }
  fs.mkdirSync(out, { recursive: true });
  fs.writeFileSync(path.join(ROOT, 'art/prompts', `${id}-r${run}.txt`), prompt + '\n');
  const saved = [];
  for (let i = 1; i <= n; i++) {
    const r = await generate(model, req);
    for (const img of imagesOf(r)) {
      const f = path.join(out, `${id}-r${run}-${saved.length + 1}.${img.mimeType.split('/')[1] || 'png'}`);
      fs.writeFileSync(f, Buffer.from(img.data, 'base64')); saved.push(path.relative(ROOT, f));
    }
    if (!imagesOf(r).length) console.log(`call ${i}: no image (${textOf(r).slice(0, 120)})`);
  }
  console.log(saved.join('\n'));
  console.log(`\nRuns row: | r${run} | ${new Date().toISOString().slice(0, 10)} | Gemini ${model} | ${saved.map(s => path.basename(s)).join(', ')} | n/a | |`);
}
if (process.argv[1] && import.meta.url.endsWith(path.basename(process.argv[1]))) main().catch(e => { console.error(e.message); process.exit(1); });
