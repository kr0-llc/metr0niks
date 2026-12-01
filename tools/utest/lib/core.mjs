// Pure functions for utest: discovery parsing, platform, selection, sharding, cache key, XML results.
// No git, no Unity, no disk here, so tests/tools/utest-check.mjs can run them anywhere.
import { createHash } from 'node:crypto';

export const DEFAULT_SECS = 15;
export const SHARD_OVERHEAD = 22;
export const ALWAYS_SIM = ['HardlightGoldenHashTests', 'HardlightCoopReplayTests', 'NetCoreTests', 'NetCoreRaidTests', 'NetCoreRaidPauseTests'];   // NetCoreTests split 2026-12-01 (d4e9013fc)
// A changed type that this many test classes name (HlTune, Raid, HlGame) picks only the tests that name a member that changed
// (kr0 2026-12-01, "can these tests be faster?": one hazard constant in HlTune picked ~140 classes, 45 minutes).
export const WIDE_TYPE = 25;
// A change inside the state hash moves only pinned hashes, which live in the ALWAYS_SIM guards (picked for any Sim/Net/Core change);
// the many tests that call StateHash compare two runs of the same build, so they are not picked by it.
export const GUARD_ONLY_MEMBERS = new Set(['StateHash']);
const COMMON = new Set(['tests', 'test', 'editor', 'main', 'data', 'type', 'name', 'item', 'list', 'base', 'game', 'unit', 'view', 'null', 'none', 'size', 'time', 'mode', 'kind', 'value', 'state', 'event', 'events']);

export const sha = (s) => createHash('sha1').update(s).digest('hex');

export function stripComments(t) {
  return t.replace(/\/\*[\s\S]*?\*\//g, ' ').replace(/\/\/[^\n]*/g, ' ');
}

const TEST_ATTR = /\[\s*(?:Test|UnityTest|TestCase|TestCaseSource)\b/g;

export function hasTests(text) { TEST_ATTR.lastIndex = 0; return TEST_ATTR.test(stripComments(text)); }

export function parseNamespace(text) {
  const m = stripComments(text).match(/\bnamespace\s+([\w.]+)\s*[;{]/);
  return m ? m[1] : '';
}

export function declaredTypes(text) {
  const out = [];
  const re = /\b(?:class|struct|enum|interface|record)\s+([A-Za-z_]\w*)/g;
  let m; const t = stripComments(text);
  while ((m = re.exec(t))) out.push(m[1]);
  return [...new Set(out)];
}

// Class names that own at least one test attribute: the outermost class whose body holds it
// (nested helper classes never own tests; brace-matched, strings and comments blanked).
export function testClasses(text, opts = {}) {
  const t = stripComments(text).replace(/@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])'/g, '""');
  const spans = [];
  const cre = /\bclass\s+([A-Za-z_]\w*)/g; let m;
  while ((m = cre.exec(t))) {
    const open = t.indexOf('{', m.index); const semi = t.indexOf(';', m.index);
    if (open < 0 || (semi >= 0 && semi < open)) continue;
    let d = 0, i = open;
    for (; i < t.length; i++) { if (t[i] === '{') d++; else if (t[i] === '}' && --d === 0) break; }
    spans.push({ name: m[1], start: open, end: i });
  }
  const owners = new Set(), live = new Set(), methods = new Map(), mixed = new Set();
  const are = new RegExp(TEST_ATTR.source, 'g');
  while ((m = are.exec(t))) {
    const inside = spans.filter((s) => s.start < m.index && m.index < s.end).sort((a, b) => a.start - b.start);
    if (!inside.length) continue;
    const c = inside[0].name; owners.add(c);
    const name = (t.slice(m.index).match(/\b(?:void|IEnumerator|Task)\s+([A-Za-z_]\w*)\s*\(/) || [])[1];
    if (!methods.has(c)) methods.set(c, new Set());
    if (!explicitAt(t, m.index) && !explicitAt(t, t.lastIndexOf('class', inside[0].start))) { live.add(c); if (name) methods.get(c).add(name); }
    else mixed.add(c);
  }
  // opts.liveMethods: {class: [test method names that are not Explicit]} for classes that hold both kinds (utest filters those by method).
  if (opts.liveMethods) { const o = {}; for (const c of mixed) if (live.has(c)) o[c] = [...methods.get(c)]; return o; }
  return opts.explicitOnly ? [...owners].filter((c) => !live.has(c)) : [...owners];
}

// Is the member (or class) whose attributes include position i marked [Explicit]? The attribute block runs from the end of the
// previous statement or brace to the first modifier or return type after i. (2026-11-23: a class filter runs its Explicit tests too,
// so --final ran QaGateProbe's 50-minute sweeps and the sentinel closed the shard as hung.)
function explicitAt(t, i) {
  if (i < 0) return false;
  const start = Math.max(t.lastIndexOf(';', i), t.lastIndexOf('{', i), t.lastIndexOf('}', i)) + 1;
  const rest = t.slice(i); const e = rest.search(/\b(?:public|private|internal|protected|static|void|IEnumerator|async|class)\b/);
  return /\bExplicit\b/.test(t.slice(start, i + (e < 0 ? rest.length : e)));
}

// asmdefAt(dir) -> parsed asmdef object or null. dir is a posix path; walks up until found.
export function platformFor(file, asmdefAt) {
  let dir = file.split('/').slice(0, -1).join('/');
  while (dir) {
    const a = asmdefAt(dir);
    if (a) {
      const inc = a.includePlatforms;
      return Array.isArray(inc) && inc.length === 1 && inc[0] === 'Editor' ? 'EditMode' : 'PlayMode';
    }
    dir = dir.split('/').slice(0, -1).join('/');
  }
  return 'PlayMode';
}

// A test assembly whose defineConstraints name a scripting define the project does not set (METR0NIKS_LABS for Metro Lab and Voxel2,
// METR0NIKS_LEGACY for the old labs) is not compiled, so Unity reports "no results" for its classes: leave them out instead of
// listing them as failures (kr0 2026-12-01: no known-red tests). UTEST_GATED=1 keeps them for a run with the define on.
const BUILTIN_DEFINES = new Set(['UNITY_INCLUDE_TESTS', 'UNITY_EDITOR']);
export function gatedAt(file, asmdefAt) {
  let dir = file.split('/').slice(0, -1).join('/');
  while (dir) {
    const a = asmdefAt(dir);
    if (a) return (a.defineConstraints || []).some((d) => !d.startsWith('!') && !BUILTIN_DEFINES.has(d));
    dir = dir.split('/').slice(0, -1).join('/');
  }
  return false;
}

// files: [{path, text}] -> [{full, short, file, platform, text}]
export function discover(files, asmdefAt) {
  const out = [];
  for (const f of files) {
    if (!hasTests(f.text)) continue;
    if (!process.env.UTEST_GATED && gatedAt(f.path, asmdefAt)) continue;
    const ns = parseNamespace(f.text);
    const platform = platformFor(f.path, asmdefAt);
    const expl = new Set(testClasses(f.text, { explicitOnly: true })); const only = testClasses(f.text, { liveMethods: true });
    for (const c of testClasses(f.text)) out.push({ full: ns ? `${ns}.${c}` : c, short: c, file: f.path, platform, text: f.text, explicitOnly: expl.has(c), ...(only[c] ? { only: only[c] } : {}) });
  }
  return out;
}

const isSimPath = (p) => /\/(Sim|Net)\//.test(p) || /(^|\/)Assets\/Core\//.test(p);

// changed: [{path, text|null}] (.cs under unity/Assets). tests: discover() result.
// Returns Map full -> [reasons].
export function pickChanged(changed, tests) {
  const picked = new Map();
  const add = (t, why) => { if (!picked.has(t.full)) picked.set(t.full, []); const a = picked.get(t.full); if (!a.includes(why)) a.push(why); };
  const testFiles = new Set(tests.map((t) => t.file));
  const testNames = new Set(tests.map((t) => t.short));
  const types = new Map(); // type -> file
  for (const c of changed) {
    if (testFiles.has(c.path)) for (const t of tests) if (t.file === c.path) add(t, `test file changed: ${c.path}`);
    if (c.text == null) continue;
    if (testFiles.has(c.path)) continue;
    for (const ty of declaredTypes(c.text)) {
      if (ty.length < 4 || !/[a-z][A-Z]/.test(ty) || COMMON.has(ty.toLowerCase()) || testNames.has(ty)) continue;
      if (!types.has(ty)) types.set(ty, c.path);
    }
  }
  const stripped = new Map(tests.map((t) => [t.full, stripComments(t.text)]));
  const membersOf = new Map(changed.map((c) => [c.path, c.text != null && c.diff != null ? changedMembers(c.diff, c.text) : null]));
  for (const [ty, file] of types) {
    const re = new RegExp(`\\b${ty}\\b`);
    const users = tests.filter((t) => re.test(stripped.get(t.full)));
    const members = membersOf.get(file);
    if (users.length >= WIDE_TYPE && members && members.size) {
      // a wide type: only the tests that name a changed member (any test naming it, since a member can be reached through another type)
      for (const m of members) {
        if (GUARD_ONLY_MEMBERS.has(m)) continue;
        const mre = new RegExp(`\\b${m}\\b`);
        for (const t of tests) if (mre.test(stripped.get(t.full))) add(t, `uses ${m} (changed in ${file}; ${ty} is named by ${users.length} classes)`);
      }
      continue;
    }
    for (const t of users) add(t, `references ${ty} (changed in ${file})`);
  }
  const sim = changed.find((c) => isSimPath(c.path));
  if (sim) for (const n of ALWAYS_SIM) for (const t of tests) if (t.short === n) add(t, `guard: ${sim.path} is Sim/Net/Core`);
  return picked;
}

// The member names a -U0 diff touches: every declaration on a changed line (either side), and for a changed line inside a body
// the declaration that encloses it in the new text. Returns null when a change cannot be placed (the caller then picks by type).
const MOD = '(?:public|private|protected|internal|static|readonly|const|override|virtual|abstract|sealed|new|unsafe|extern|async|partial|volatile|event)';
const DECL = new RegExp(`^\\s*(?:\\[[^\\]]*\\]\\s*)*(?:${MOD}\\s+)+(?:[\\w<>\\[\\],.?]+(?:\\s*<[^>]*>)?\\s+)?([A-Za-z_]\\w*)\\s*(?:\\(|=>|=|;|\\{|$)`);
const DECL_BARE = /^\s*(?:void|bool|int|float|double|string|IEnumerator)\s+([A-Za-z_]\w*)\s*\(/;
const TYPE_DECL = /\b(?:class|struct|enum|interface|record)\s+[A-Za-z_]\w*/;
function declNames(line) {
  const l = line.replace(/\/\/.*$/, '');
  const m = l.match(DECL) || l.match(DECL_BARE); if (!m) return [];
  const out = [m[1]];
  if (/\bconst\b|\breadonly\b|^\s*(?:\[[^\]]*\]\s*)*(?:public|internal|private|protected)\s+(?:static\s+)?[\w<>\[\]]+\s+\w+\s*=/.test(l)) {
    const more = /,\s*([A-Za-z_]\w*)\s*=/g; let k; while ((k = more.exec(l))) out.push(k[1]);
  }
  return out;
}
export function changedMembers(diff, text) {
  const names = new Set(); const lines = text.split('\n'); let placed = true;
  const enclosing = (i) => {   // i: 0-based line in the new text
    for (let j = Math.min(i, lines.length - 1); j >= 0; j--) {
      const td = stripComments(lines[j]).match(/\b(class|struct|enum|interface|record)\s+([A-Za-z_]\w*)/);
      if (td) {
        if (j === i) return [td[2]];   // the type's own line (a one-line struct, a base list): its name
        if (td[1] === 'enum') { const w = stripComments(lines[i]).match(/\b[A-Z]\w*/g); return w && w.length ? w : null; }   // enum members on the line
        return null;   // a change at type level (attributes, between members)
      }
      const d = declNames(lines[j]); if (d.length) return d;
    }
    return null;
  };
  for (const raw of diff.split('\n')) {
    const h = raw.match(/^@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@/);
    if (h) {
      const start = +h[1], count = h[2] === undefined ? 1 : +h[2];
      for (let k = 0; k < Math.max(1, count); k++) {
        const line = lines[start - 1 + k] ?? '';
        if (count > 0 && !line.trim()) continue;   // a blank line added
        const e = enclosing(count === 0 ? start - 1 : start - 1 + k);
        if (e) e.forEach((n) => names.add(n)); else placed = false;
      }
      continue;
    }
    if (/^[-+](?![-+])/.test(raw)) for (const n of declNames(raw.slice(1))) names.add(n);
  }
  return placed ? names : null;
}

export function resolveClass(name, tests) {
  const hit = tests.filter((t) => t.full === name || t.short === name);
  return hit;
}

// Longest-processing-time-first. items [{name, secs}] -> shards [{items, secs}]
export function lpt(items, n) {
  const k = Math.max(1, Math.min(n, items.length));
  const shards = Array.from({ length: k }, () => ({ items: [], secs: 0 }));
  for (const it of [...items].sort((a, b) => b.secs - a.secs || a.name.localeCompare(b.name))) {
    shards.sort((a, b) => a.secs - b.secs);
    shards[0].items.push(it); shards[0].secs += it.secs;
  }
  return shards.filter((s) => s.items.length).sort((a, b) => b.secs - a.secs);
}

export const predictWall = (shards) => shards.length ? Math.max(...shards.map((s) => s.secs)) + SHARD_OVERHEAD : 0;

export function median(a) {
  if (!a.length) return null;
  const s = [...a].sort((x, y) => x - y); const m = s.length >> 1;
  return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2;
}

// inputs: { trees: [sha...], diffSha, untracked: [{path, content}] }. Docs-only commits do not change it.
export function cacheKey({ trees, diffSha, untracked }) {
  const u = [...untracked].sort((a, b) => a.path.localeCompare(b.path)).map((f) => `${f.path}:${sha(f.content)}`).join('\n');
  return sha([...trees, diffSha || '', u].join('|')).slice(0, 20);
}

// only: {full class: [method names]} for classes that also hold [Explicit] tests: a class filter would run those too (NUnit selects an
// Explicit test whose parent the filter names), so those classes are named by anchored method regexes instead.
export function filterArg(shardClasses, style = 'plain', only = {}) {
  const esc = (s) => s.replace(/\./g, '\\.');
  return shardClasses.flatMap((c) => only[c] ? only[c].map((m) => `^${esc(c)}\\.${m}(\\(.*)?$`) : [style === 'anchored' ? `^${esc(c)}\\.` : c]).join(';');
}

const unxml = (s) => s.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&amp;/g, '&');
const attr = (tag, name) => { const m = tag.match(new RegExp(`\\s${name}="([^"]*)"`)); return m ? unxml(m[1]) : null; };

// -> {classes: {full: {total, passed, failed, duration, result}}, failures: [{cls, name, message}], duration}
export function parseResults(xml) {
  const classes = {};
  const failures = [];
  const root = xml.match(/<test-run\b[^>]*>/);
  for (const m of xml.matchAll(/<test-suite\b[^>]*type="TestFixture"[^>]*>/g)) {
    const tag = m[0]; const full = attr(tag, 'fullname').replace(/\(.*\)$/, '');   // a parameterised fixture's instances, e.g. Ns.Class(Profile), count as Ns.Class
    const c = classes[full] || (classes[full] = { total: 0, passed: 0, failed: 0, duration: 0, result: '' });
    c.total += +attr(tag, 'total') || 0; c.passed += +attr(tag, 'passed') || 0; c.failed += +attr(tag, 'failed') || 0;
    c.duration += +attr(tag, 'duration') || 0; c.result = attr(tag, 'result');
  }
  for (const m of xml.matchAll(/<test-case\b[^>]*result="Failed"[^>]*>([\s\S]*?)<\/test-case>/g)) {
    const tag = m[0].match(/^<test-case\b[^>]*>/)[0];
    const msg = (m[1].match(/<message>\s*(?:<!\[CDATA\[([\s\S]*?)\]\]>|([\s\S]*?))\s*<\/message>/) || []);
    failures.push({ cls: attr(tag, 'classname'), name: attr(tag, 'fullname'), message: unxml(msg[1] ?? msg[2] ?? '').split('\n').slice(0, 3).join('\n') });
  }
  return { classes, failures, duration: root ? +attr(root[0], 'duration') || 0 : 0 };
}

export const classPassed = (c) => !!c && c.failed === 0 && c.passed > 0;
