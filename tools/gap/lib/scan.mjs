// Scans the Unity code and decides, per requirement, whether the game has it.
// Evidence comes from probes: regexes that a built feature leaves in the code. Curated probes live in
// tools/gap/probes.json; a requirement without any gets probes derived from its title (CamelCase names), which
// is weaker, so its status is marked "guessed".
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';

export const CODE_ROOTS = ['unity/Assets/Hardlight', 'unity/Assets/Core'];

export function indexCode(root, roots = CODE_ROOTS) {
  const files = new Map();
  const walk = (dir) => {
    let names; try { names = readdirSync(dir); } catch { return; }
    for (const n of names) {
      const p = join(dir, n); const st = statSync(p);
      if (st.isDirectory()) walk(p);
      else if (n.endsWith('.cs')) files.set(relative(root, p).replaceAll('\\', '/'), readFileSync(p, 'utf8'));
    }
  };
  for (const r of roots) walk(join(root, r));
  return files;
}

const STOP = new Set(['the', 'and', 'with', 'in', 'of', 'on', 'a', 'to', 'for', 'full', 'settings', 'pod', 'boss', 'drop']);

export function derivedProbes(req) {
  const words = req.title.replace(/\(.*?\)/g, '').split(/[^A-Za-z0-9]+/).filter((w) => w && !STOP.has(w.toLowerCase()));
  if (!words.length) return [];
  const camel = words.map((w) => w[0].toUpperCase() + w.slice(1).toLowerCase()).join('');
  return [{ re: `\\b${camel}\\b`, why: `a type or member named ${camel}` }];
}

// Returns { status, coverage, guessed, evidence: [{ probe, hits: ['path:line'] }] }.
export function probe(req, files, curated) {
  const probes = curated?.probes?.length ? curated.probes : derivedProbes(req);
  const guessed = !curated?.probes?.length;
  if (!probes.length) return { status: 'unknown', coverage: 0, guessed, evidence: [] };
  let met = 0; const evidence = [];
  for (const p of probes) {
    const re = new RegExp(p.re, 'm'); const hits = [];
    for (const [path, text] of files) {
      if (p.path && !path.includes(p.path)) continue;
      if (!p.tests && /\/Tests\//.test(path)) continue;   // a test that names a feature is not the feature
      const m = re.exec(text);
      if (m) hits.push(`${path}:${text.slice(0, m.index).split('\n').length}`);
      if (hits.length >= 3) break;
    }
    if (hits.length) met++;
    evidence.push({ probe: p.why || p.re, hits });
  }
  const coverage = met / probes.length;
  const status = coverage >= 0.999 ? 'present' : coverage > 0 ? 'partial' : 'missing';
  return { status, coverage, guessed, evidence };
}
