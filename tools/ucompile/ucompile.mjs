#!/usr/bin/env node
// npm run ucompile: compile this checkout's (or a pushed ref's) Unity C# without a Unity Editor. It reuses the compiler response
// files (.rsp) Unity's last compile wrote in a warm runner folder (Library/Bee/artifacts/<dag>/<Assembly>.rsp): same defines,
// references, analyzers and language version. Each project assembly's source list is swapped for the checkout's files, its
// references to other project assemblies point at the fresh outputs, and Unity's own csc runs on it. No Editor slot, no Library
// writes, no inotify watchers. tools/ucompile/README.md.
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve, relative, sep } from 'node:path';
import { readFileSync, writeFileSync, existsSync, mkdirSync, readdirSync, statSync, rmSync, mkdtempSync } from 'node:fs';
import { spawn, spawnSync } from 'node:child_process';
import { homedir, tmpdir, cpus } from 'node:os';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '../..');

export function parseArgs(argv) {
  const o = { ref: null, library: process.env.UCOMPILE_LIBRARY || null, only: [], jobs: Math.max(1, Math.min(4, cpus().length >> 2)), warn: false, keep: false, json: null };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--ref') o.ref = argv[++i]; else if (a === '--library') o.library = argv[++i];
    else if (a === '--only') o.only.push(...argv[++i].split(',').filter(Boolean)); else if (a === '--jobs') o.jobs = Math.max(1, +argv[++i]);
    else if (a === '--warnings') o.warn = true; else if (a === '--keep') o.keep = true; else if (a === '--json') o.json = argv[++i];
    else throw new Error(`unknown flag ${a} (see tools/ucompile/README.md)`);
  }
  return o;
}

// The warm Library to borrow .rsp files from: --library, else the folder (this checkout's unity/, then the utest pool) whose
// Bee dag was written last. Only read.
export function findLibrary(cands) {
  let best = null;
  for (const u of cands) {
    const art = join(u, 'Library/Bee/artifacts'); if (!existsSync(art)) continue;
    for (const d of readdirSync(art)) {
      if (!d.endsWith('.dag')) continue; const p = join(art, d, 'Hardlight.Runtime.rsp'); if (!existsSync(p)) continue;
      const t = statSync(p).mtimeMs; if (!best || t > best.t) best = { unity: u, dag: join(art, d), t };
    }
  }
  return best;
}

// One .rsp -> its options (every line that is not a source), its sources and the project assemblies it references.
export function parseRsp(text, projectNames) {
  const opts = [], sources = [], deps = [];
  for (const line of text.split('\n')) {
    const l = line.trim(); if (!l) continue;
    const src = l.match(/^"((?:Assets|Packages)\/[^"]+\.cs)"$/);
    if (src) { sources.push(src[1]); continue; }
    const r = l.match(/^-r:"Library\/(?:Bee\/artifacts\/[^/]+|ScriptAssemblies)\/([^"/]+?)(?:\.ref)?\.dll"$/);
    if (r && projectNames.has(r[1])) { deps.push(r[1]); opts.push({ dep: r[1] }); continue; }
    opts.push(l);
  }
  return { opts, sources, deps };
}

// The assembly a new .cs file belongs to: the nearest folder above it with an .asmdef (its name) or an .asmref (the name or GUID it
// points at); none: Assembly-CSharp-Editor under an Editor folder, else Assembly-CSharp. `tree` maps folder -> {asmdef, asmref}.
export function ownerOf(path, tree, guidToName) {
  const parts = path.split('/');
  for (let k = parts.length - 1; k > 0; k--) {
    const dir = parts.slice(0, k).join('/'); const t = tree.get(dir); if (!t) continue;
    if (t.asmdef) return t.asmdef;
    if (t.asmref) return t.asmref.startsWith('GUID:') ? guidToName.get(t.asmref.slice(5)) || null : t.asmref;
  }
  return parts.includes('Editor') ? 'Assembly-CSharp-Editor' : 'Assembly-CSharp';
}

// csc output -> error lines with paths made repo-relative (unity/Assets/...), warnings only with --warnings.
export function diagnostics(out, srcRoot, warn) {
  const keep = [];
  for (const l of out.split('\n')) {
    if (!/: error [A-Z]+\d+:/.test(l) && !(warn && /: warning CS\d+:/.test(l))) continue;
    let s = l.trim(); if (s.startsWith(srcRoot + '/')) s = s.slice(srcRoot.length + 1);
    s = s.replace(/^(?:\.\.\/)*(Assets|Packages)\//, 'unity/$1/');
    if (!s.startsWith('unity/')) s = s.replace(/^(Assets|Packages)\//, 'unity/$1/');
    keep.push(s);
  }
  return [...new Set(keep)];
}

function git(args, opts = {}) { const r = spawnSync('git', args, { cwd: ROOT, encoding: 'utf8', maxBuffer: 1 << 28, ...opts }); if (r.status !== 0) throw new Error(`git ${args.join(' ')}: ${r.stderr}`); return r.stdout; }

// The source tree: this checkout's unity/ (tracked plus untracked, not ignored), or a ref extracted with git archive (.cs, .asmdef,
// .asmref, .meta of asmdefs only).
function sourceTree(o, work) {
  if (!o.ref) {
    const tracked = git(['ls-files', '--', 'unity/Assets', 'unity/Packages']).split('\n');
    const untracked = git(['ls-files', '-o', '--exclude-standard', '--', 'unity/Assets', 'unity/Packages']).split('\n');
    return { root: join(ROOT, 'unity'), files: new Set([...tracked, ...untracked].filter(Boolean).map((p) => p.slice('unity/'.length))), label: 'working tree' };
  }
  const sha = git(['rev-parse', '--verify', `${o.ref}^{commit}`]).trim();
  const dir = join(work, 'src'); mkdirSync(dir, { recursive: true });
  const rows = git(['ls-tree', '-r', sha, '--', 'unity/Assets', 'unity/Packages']).split('\n').filter(Boolean)
    .map((l) => { const [meta, path] = l.split('\t'); return { oid: meta.split(' ')[2], path }; });
  const want = rows.filter((r) => /\.(cs|asmdef|asmref)$|\.asmdef\.meta$/.test(r.path));
  const cat = spawnSync('git', ['cat-file', '--batch'], { cwd: ROOT, input: want.map((r) => r.oid).join('\n') + '\n', maxBuffer: 1 << 30 });
  if (cat.status !== 0) throw new Error('git cat-file: ' + cat.stderr);
  let at = 0; const buf = cat.stdout;
  for (const r of want) {
    const nl = buf.indexOf(10, at); const size = +buf.toString('utf8', at, nl).split(' ')[2]; const body = buf.subarray(nl + 1, nl + 1 + size); at = nl + 2 + size;
    const p = join(dir, r.path); mkdirSync(dirname(p), { recursive: true }); writeFileSync(p, body);
  }
  const files = rows.map((r) => r.path.slice('unity/'.length));
  return { root: join(dir, 'unity'), files: new Set(files), label: `${o.ref} (${sha.slice(0, 9)})`, sha };
}

function asmTree(root, files) {
  const tree = new Map(), guidToName = new Map(), names = new Map();
  for (const f of files) {
    if (!f.endsWith('.asmdef') && !f.endsWith('.asmref')) continue;
    let j; try { j = JSON.parse(readFileSync(join(root, f), 'utf8')); } catch { continue; }
    const dir = f.slice(0, f.lastIndexOf('/')); const t = tree.get(dir) || {}; tree.set(dir, t);
    if (f.endsWith('.asmdef')) {
      t.asmdef = j.name; names.set(j.name, f);
      try { const g = readFileSync(join(root, f + '.meta'), 'utf8').match(/^guid: *([0-9a-f]+)/m); if (g) guidToName.set(g[1], j.name); } catch {}
    } else t.asmref = j.reference;
  }
  return { tree, guidToName, names };
}

function csc(dotnet, cscDll, rsp, cwd) {
  return new Promise((done) => {
    const p = spawn(dotnet, ['exec', cscDll, '/nostdlib', '/noconfig', '/shared', `@${rsp}`], { cwd, stdio: ['ignore', 'pipe', 'pipe'] });
    let out = ''; p.stdout.on('data', (d) => (out += d)); p.stderr.on('data', (d) => (out += d)); p.on('exit', (code) => done({ code, out }));
  });
}

export async function main(argv) {
  const o = parseArgs(argv); const t0 = Date.now();
  const pool = (process.env.UTEST_POOL || join(homedir(), 'Developer/Metr0niks-run-<n>/unity'));
  const cands = o.library ? [o.library] : [join(ROOT, 'unity'), ...[1, 2, 3, 4, 5, 6].map((n) => pool.replace('<n>', n))];
  const lib = findLibrary(cands);
  if (!lib) { console.error('ucompile: no warm Unity Library with compiler response files (run utest once, or pass --library <unity dir>)'); return 2; }
  // Unity's own compiler: the dotnet and csc.dll the dag's actions name.
  const dagJson = join(lib.dag, '../../', readdirSync(join(lib.dag, '../..')).find((f) => f === lib.dag.split('/').pop() + '.json') || '');
  let dotnet, cscDll;
  try { const m = readFileSync(dagJson, 'utf8').match(/\\"([^"\\]+\/DotNetSdk\/dotnet)\\" exec \\"([^"\\]+\/csc\.dll)\\"/); if (m) [dotnet, cscDll] = [m[1], m[2]]; } catch {}
  if (!dotnet || !existsSync(dotnet)) { console.error(`ucompile: cannot find Unity's csc from ${dagJson}`); return 2; }

  const work = mkdtempSync(join(process.env.UCOMPILE_TMP || tmpdir(), 'ucompile-'));
  try {
    const src = sourceTree(o, work);
    const { tree, guidToName, names } = asmTree(src.root, src.files);
    const rsps = readdirSync(lib.dag).filter((f) => f.endsWith('.rsp') && !f.endsWith('.mvfrm.rsp'));
    const raw = new Map(rsps.map((f) => [f.slice(0, -4), readFileSync(join(lib.dag, f), 'utf8')]));
    // Project assemblies: those with sources under Assets/ (packages stay the runner's prebuilt dlls).
    const project = new Set([...raw].filter(([, t]) => /^"Assets\//m.test(t)).map(([n]) => n));
    const asm = new Map([...project].map((n) => [n, parseRsp(raw.get(n), project)]));
    const notes = [];
    for (const n of names.keys()) if (!project.has(n) && !raw.has(n)) notes.push(`new assembly ${n} (${names.get(n)}) has no Unity compile yet: not checked`);
    {
      const a = join(src.root, 'Packages/manifest.json'), b = join(lib.unity, 'Packages/manifest.json');
      try { if (!o.ref && readFileSync(a, 'utf8') !== readFileSync(b, 'utf8')) notes.push('Packages/manifest.json differs from the warm Library: package changes need a Unity compile (utest)'); } catch {}
    }
    // Sources: keep each known file the tree still has (or, if git ignores it, the runner's copy, e.g. a linked pack); add new files.
    const known = new Set();
    for (const [n, a] of asm) {
      const keep = [];
      for (const s of a.sources) {
        known.add(s);
        if (src.files.has(s)) keep.push(join(src.root, s));
        else if (!o.ref ? existsSync(join(src.root, s)) : false) keep.push(join(src.root, s));
        else if (existsSync(join(lib.unity, s)) && spawnSync('git', ['check-ignore', '-q', 'unity/' + s], { cwd: ROOT }).status === 0) keep.push(join(lib.unity, s));
      }
      a.files = keep;
    }
    for (const f of src.files) {
      if (!f.endsWith('.cs') || known.has(f) || !f.startsWith('Assets/')) continue;
      const owner = ownerOf(f, tree, guidToName);
      if (owner && asm.has(owner)) asm.get(owner).files.push(join(src.root, f));
      else if (owner && !names.has(owner)) notes.push(`${f}: belongs to ${owner}, which the warm Library does not compile: not checked`);
    }
    const sel = o.only.length ? new Set([...asm.keys()].filter((n) => o.only.some((x) => n === x))) : new Set(asm.keys());
    // Pull in what the selected assemblies depend on.
    for (let grew = true; grew;) { grew = false; for (const n of [...sel]) for (const d of asm.get(n).deps) if (!sel.has(d)) { sel.add(d); grew = true; } }

    const out = join(work, 'out'); mkdirSync(out);
    const write = (n) => {
      const a = asm.get(n); const lines = [];
      for (const x of a.opts) {
        if (typeof x === 'object') { lines.push(`-r:"${join(out, x.dep + '.ref.dll')}"`); continue; }
        if (x.startsWith('-out:')) { lines.push(`-out:"${join(out, n + '.dll')}"`); continue; }
        if (x.startsWith('-refout:')) { lines.push(`-refout:"${join(out, n + '.ref.dll')}"`); continue; }
        lines.push(x.replace(/"Library\//g, `"${lib.unity}/Library/`));
      }
      for (const f of a.files) lines.push(`"${f}"`);
      const p = join(work, n + '.rsp'); writeFileSync(p, lines.join('\n') + '\n'); return p;
    };
    const done = new Map(); const errors = []; const order = [...sel];
    const ready = (n) => asm.get(n).deps.filter((d) => sel.has(d)).every((d) => done.has(d));
    const running = new Set();
    await new Promise((fin) => {
      const pump = () => {
        if (done.size === sel.size) return fin();
        for (const n of order) {
          if (running.size >= o.jobs) break;
          if (done.has(n) || running.has(n) || !ready(n)) continue;
          if (asm.get(n).deps.some((d) => sel.has(d) && done.get(d) !== 'ok')) { done.set(n, 'skipped'); continue; }
          running.add(n);
          csc(dotnet, cscDll, write(n), src.root).then((r) => {
            running.delete(n); const d = diagnostics(r.out, src.root, o.warn);
            done.set(n, r.code === 0 ? 'ok' : 'fail');
            if (r.code !== 0) errors.push({ asm: n, lines: d.length ? d : r.out.split('\n').slice(-10) });
            else if (o.warn && d.length) errors.push({ asm: n, lines: d, warnOnly: true });
            pump();
          });
        }
        if (!running.size && done.size < sel.size) { for (const n of order) if (!done.has(n)) done.set(n, 'skipped'); fin(); }
      };
      pump();
    });
    const failed = [...done].filter(([, s]) => s === 'fail').map(([n]) => n), skipped = [...done].filter(([, s]) => s === 'skipped').map(([n]) => n);
    for (const e of errors) { console.log(`\n${e.asm}${e.warnOnly ? ' (warnings)' : ''}:`); for (const l of e.lines.slice(0, 60)) console.log('  ' + l); }
    for (const n of notes) console.log('note: ' + n);
    const ok = !failed.length;
    const secs = ((Date.now() - t0) / 1000).toFixed(1);
    console.log(`\nucompile ${ok ? 'PASS' : 'FAIL'}: ${src.label}, ${sel.size} assemblies (${failed.length} failed${skipped.length ? `, ${skipped.length} skipped behind a failure` : ''}), ${secs}s; rsp from ${relative(homedir(), lib.unity)}`);
    if (o.json) writeFileSync(o.json, JSON.stringify({ ok, ref: o.ref, sha: src.sha || null, secs: +secs, failed, skipped, errors, notes, library: lib.unity, at: new Date().toISOString() }, null, 1));
    return ok ? 0 : 1;
  } finally { if (!o.keep) rmSync(work, { recursive: true, force: true }); else console.log('kept ' + work); }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main(process.argv.slice(2)).then((c) => process.exit(c), (e) => { console.error(e.stack || e.message); process.exit(2); });
}
