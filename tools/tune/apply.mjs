// Apply a Sandbox tuning request to the game source (plan 2026-12-09-sandbox-redesign, slice 7).
// node tools/tune/apply.mjs [--dry] [--allow-partial] [--root <dir>] <request.json>
// The Sandbox (Tune > Profiles > Apply to game) writes tuning-runs/apply/<date>-<name>.json; this tool rewrites each plain numeric default in the named C# file.
// It never touches an expression (2.4f * SpeedK, a method call, an array): those are listed as manual edits. A stale request (the source no longer holds `old`) is refused.
// Landing a request is a Full crew slice (protocol bump, goldens): the reminder prints at the end.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO = path.resolve(HERE, '..', '..');
const LITERAL = /^[-+]?(\d+\.?\d*|\.\d+)([eE][-+]?\d+)?[fFdDmMuUlL]*$/;

// Same length as the source, with comments and strings blanked, so offsets match the real text.
export function mask(src) {
  const out = src.split('');
  let i = 0;
  const blank = (a, b) => { for (let k = a; k < b; k++) if (out[k] !== '\n') out[k] = ' '; };
  while (i < src.length) {
    const c = src[i], d = src[i + 1];
    if (c === '/' && d === '/') { let j = src.indexOf('\n', i); if (j < 0) j = src.length; blank(i, j); i = j; }
    else if (c === '/' && d === '*') { let j = src.indexOf('*/', i + 2); j = j < 0 ? src.length : j + 2; blank(i, j); i = j; }
    else if (c === '"') { let j = i + 1; while (j < src.length && src[j] !== '"' && src[j] !== '\n') j += src[j] === '\\' ? 2 : 1; blank(i + 1, j); i = j + 1; }
    else i++;
  }
  return out.join('');
}

function fmt(v, hadDot, suffix) {
  let s = String(v);
  if (/e/i.test(s)) return null;
  if (Number.isInteger(v)) { if (hadDot || /[fFdD]/.test(suffix)) s += hadDot ? '.0' : ''; }
  else if (!hadDot && !/[fFdDmM]/.test(suffix)) return null; // an int field cannot take a fraction
  return s + suffix;
}

function same(a, b, suffix) {
  if (/[fF]/.test(suffix) || !Number.isInteger(a)) { a = Math.fround(a); b = Math.fround(b); }
  return Math.abs(a - b) <= 1e-6 * Math.max(1, Math.abs(a));
}

/** Other declarations in the file whose initialiser names `name` (a derived constant moves when `name` moves). Names only, in file order. */
export function alsoMoves(text, name) {
  const m = mask(text);
  const id = new RegExp('(?<![\\w.])' + name.replace(/[$]/g, '\\$') + '(?![\\w])');
  const out = [];
  for (const h of m.matchAll(/(?<![\w.])([A-Za-z_]\w*)\s*=(?![=>])/g)) {
    if (h[1] === name) continue;
    const start = h.index + h[0].length;
    let depth = 0, end = start;
    for (; end < m.length; end++) {
      const c = m[end];
      if ('({['.includes(c)) depth++;
      else if (')}]'.includes(c)) { if (depth === 0) break; depth--; }
      else if ((c === ',' || c === ';') && depth === 0) break;
    }
    if (id.test(m.slice(start, end)) && !out.includes(h[1])) out.push(h[1]);
  }
  return out;
}

/** Rewrite one declaration. Returns {ok:true,text,line,before,after} or {ok:false,manual:bool,reason}. */
export function rewrite(text, symbol, oldV, newV) {
  const name = symbol.split('.').pop();
  const m = mask(text);
  const re = new RegExp('(?<![\\w.])' + name.replace(/[$]/g, '\\$') + '\\s*=(?!=)', 'g');
  const hits = [...m.matchAll(re)].filter(h => {
    const before = m.slice(Math.max(0, h.index - 1), h.index);
    return before !== '.'; // a declaration, not `x.Name = v`
  });
  if (hits.length === 0) return { ok: false, manual: false, reason: `no declaration of ${name}` };
  if (hits.length > 1) return { ok: false, manual: false, reason: `${name} is declared ${hits.length} times in the file (ambiguous)` };
  const start = hits[0].index + hits[0][0].length;
  let depth = 0, end = start;
  for (; end < m.length; end++) {
    const c = m[end];
    if ('({['.includes(c)) depth++;
    else if (')}]'.includes(c)) { if (depth === 0) break; depth--; }
    else if ((c === ',' || c === ';') && depth === 0) break;
  }
  const raw = m.slice(start, end);
  const lead = raw.length - raw.trimStart().length;
  const expr = raw.trim();
  if (!LITERAL.test(expr)) return { ok: false, manual: true, reason: `${name} is the expression "${expr.replace(/\s+/g, ' ')}", edit it by hand` };
  const cur = parseFloat(expr);
  const suffix = (expr.match(/[fFdDmMuUlL]+$/) || [''])[0];
  if (!same(cur, oldV, suffix)) return { ok: false, manual: false, reason: `stale: the source has ${expr}, the request says old ${oldV}` };
  const nf = fmt(newV, /\./.test(expr), suffix);
  if (nf === null) return { ok: false, manual: false, reason: `cannot write ${newV} over ${expr} (integer field or exponent)` };
  const a = start + lead, b = a + expr.length;
  const out = text.slice(0, a) + nf + text.slice(b);
  const ls = text.lastIndexOf('\n', a) + 1;
  let le = text.indexOf('\n', b); if (le < 0) le = text.length;
  const le2 = out.indexOf('\n', a + nf.length);
  return { ok: true, text: out, line: text.slice(0, a).split('\n').length, before: text.slice(ls, le), after: out.slice(ls, le2 < 0 ? out.length : le2) };
}

export function checkRequest(req) {
  if (!req || typeof req !== 'object') return 'request is not an object';
  if (!Array.isArray(req.changes)) return 'request has no changes array';
  for (const c of req.changes) {
    if (!c || typeof c.key !== 'string' || typeof c.old !== 'number' || typeof c.new !== 'number') return 'every change needs key, old and new (numbers)';
    if (c.symbol !== 'manual' && (typeof c.file !== 'string' || typeof c.symbol !== 'string')) return `change ${c.key} needs file and symbol (or symbol "manual")`;
  }
  return null;
}

/** Plan or perform a request. Returns {results, wrote}; results are {key,status:'ok'|'manual'|'refused',...}. */
export function run(req, { root = REPO, dry = false, allowPartial = false } = {}) {
  const bad = checkRequest(req);
  if (bad) return { error: bad, results: [], wrote: [] };
  const files = new Map(); // abs path -> current text
  const results = [];
  for (const c of req.changes) {
    if (c.symbol === 'manual' || !c.file) { results.push({ key: c.key, status: 'manual', reason: `${c.key} has no single literal in the source (${c.note || 'array, flag or derived'}): edit by hand` }); continue; }
    const abs = path.resolve(root, c.file);
    if (!abs.startsWith(path.resolve(root) + path.sep)) { results.push({ key: c.key, status: 'refused', reason: `file ${c.file} is outside the repo` }); continue; }
    if (!files.has(abs)) { if (!fs.existsSync(abs)) { results.push({ key: c.key, status: 'refused', reason: `no file ${c.file}` }); continue; } files.set(abs, fs.readFileSync(abs, 'utf8')); }
    const r = rewrite(files.get(abs), c.symbol, c.old, c.new);
    if (!r.ok) { results.push({ key: c.key, status: r.manual ? 'manual' : 'refused', reason: r.reason }); continue; }
    const also = alsoMoves(files.get(abs), c.symbol.split('.').pop());
    files.set(abs, r.text);
    results.push({ key: c.key, status: 'ok', file: c.file, symbol: c.symbol, line: r.line, before: r.before, after: r.after, also });
  }
  const failed = results.some(r => r.status !== 'ok');
  const wrote = [];
  if (!dry && (!failed || allowPartial)) {
    for (const [abs, text] of files) {
      if (text !== fs.readFileSync(abs, 'utf8')) { fs.writeFileSync(abs, text); wrote.push(path.relative(root, abs)); }
    }
  }
  return { results, wrote, failed };
}

function main(argv) {
  const args = argv.slice(2);
  const flag = f => { const i = args.indexOf(f); if (i >= 0) args.splice(i, 1); return i >= 0; };
  const dry = flag('--dry'), allowPartial = flag('--allow-partial');
  let root = REPO; const ri = args.indexOf('--root'); if (ri >= 0) { root = path.resolve(args[ri + 1]); args.splice(ri, 2); }
  const file = args[0];
  if (!file) { console.error('usage: node tools/tune/apply.mjs [--dry] [--allow-partial] [--root <dir>] <request.json>'); return 2; }
  let req; try { req = JSON.parse(fs.readFileSync(file, 'utf8')); } catch (e) { console.error('cannot read request: ' + e.message); return 2; }
  const out = run(req, { root, dry, allowPartial });
  if (out.error) { console.error('bad request: ' + out.error); return 2; }
  console.log(`${dry ? 'DRY RUN' : 'APPLY'} ${req.name || path.basename(file)}: ${req.changes.length} change(s)`);
  for (const r of out.results) {
    if (r.status === 'ok') { console.log(`\n--- ${r.file}:${r.line}  (${r.symbol})\n- ${r.before.trim()}\n+ ${r.after.trim()}`); if (r.also && r.also.length) console.log(`  also moves: ${r.also.join(', ')} (their initialisers name ${r.symbol.split('.').pop()}; the game that lands differs from the one tuned unless the Sandbox moved them too)`); }
    else console.log(`\n${r.status.toUpperCase()} ${r.key}: ${r.reason}`);
  }
  const ok = out.results.filter(r => r.status === 'ok').length;
  console.log(`\n${ok} rewritable, ${out.results.filter(r => r.status === 'manual').length} manual, ${out.results.filter(r => r.status === 'refused').length} refused.`);
  if (out.wrote.length) console.log('Wrote: ' + out.wrote.join(', '));
  else if (!dry) console.log('Nothing written.');
  console.log('\nLanding this is a crew slice: npm run reserve (protocol bump), move the HlBuild.Protocol pins, re-record the goldens in their own commit,\nnpm run simtest, add a sweep row (source sandbox-apply) and a line in tuning-runs/README.md.');
  return out.failed && !allowPartial ? 1 : 0;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) process.exit(main(process.argv));
