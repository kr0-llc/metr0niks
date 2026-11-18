// npm test (run from qa-report-check.mjs): every dev console scenario (unity/Assets/Hardlight/Dev/Scenarios/*.json) and every QA repro
// (feedback/synthetic/qa/repro/*.json) and break-plan scenario (feedback/synthetic/qa/plans/*.json) is a DevScenario: only known fields, the right types, a name matching a built-in's file,
// and only registered console commands in commands[] and script[].cmd. The field list is checked against DevScenario.cs and the
// command list is read from the Add("name", ...) lines of DevConsole*.cs, so a renamed field or command fails here first.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const DEV = path.join(ROOT, 'unity/Assets/Hardlight/Dev');
const BUILTIN = path.join(DEV, 'Scenarios');
const REPRO = path.join(ROOT, 'feedback/synthetic/qa/repro');
const PLANS = path.join(ROOT, 'feedback/synthetic/qa/plans');   // break-plan scenarios (anomaly-hunter plan mode): <date>-<slug>.json

// field -> type ('int', 'num', 'str', 'bool', 'strs', 'ints', 'flags', 'steps')
export const FIELDS = {
  name: 'str', note: 'str', level: 'int', wave: 'int', seed: 'str', scrap: 'int', rscrap: 'int', loadout: 'str', fit: 'strs', hand: 'ints',
  bandwidth: 'num', flags: 'flags', spawns: 'strs', camera: 'str', netsight: 'bool', commands: 'strs', script: 'steps',
  mk: 'int', netmk: 'int', elites: 'int', items: 'strs', check: 'bool',
};
const FLAGS = { god: 'bool', noclip: 'bool', freeze: 'bool', infinite: 'strs' };
const PRESETS = ['starter', 'tank', 'sniper', 'demolition', 'runner', 'brawler'];
const CAMERAS = ['chase', 'far', 'shoulder', 'topdown'];
const KINDS = ['drone', 'walker', 'sniper', 'tick', 'bulwark', 'boss'];
const INFINITE = ['heat', 'bandwidth', 'ammo'];

const src = fs.readdirSync(DEV).filter(f => /^DevConsole.*\.cs$/.test(f)).map(f => fs.readFileSync(path.join(DEV, f), 'utf8')).join('\n');
export const COMMANDS = [...src.matchAll(/\bAdd\("([a-z]+)"/g)].map(m => m[1]);
const scenarioCs = fs.readFileSync(path.join(DEV, 'DevScenario.cs'), 'utf8');

const isInt = v => Number.isInteger(v);
function typeOk(t, v) {
  switch (t) {
    case 'int': return isInt(v);
    case 'num': return typeof v === 'number' && Number.isFinite(v);
    case 'str': return typeof v === 'string';
    case 'bool': return typeof v === 'boolean';
    case 'strs': return Array.isArray(v) && v.every(x => typeof x === 'string');
    case 'ints': return Array.isArray(v) && v.every(isInt);
    case 'flags': return v && typeof v === 'object' && !Array.isArray(v);
    case 'steps': return Array.isArray(v) && v.every(s => s && typeof s === 'object' && typeof s.cmd === 'string' && typeof s.t === 'number');
  }
  return false;
}

export function validateScenario(s, file = 'scenario') {
  const e = [];
  if (!s || typeof s !== 'object' || Array.isArray(s)) return [`${file}: not an object`];
  for (const [k, v] of Object.entries(s)) {
    if (!(k in FIELDS)) { e.push(`unknown field ${k}`); continue; }
    if (!typeOk(FIELDS[k], v)) e.push(`${k} must be ${FIELDS[k]}`);
  }
  if (s.flags && typeof s.flags === 'object') for (const [k, v] of Object.entries(s.flags)) {
    if (!(k in FLAGS)) e.push(`unknown flag ${k}`);
    else if (!typeOk(FLAGS[k], v)) e.push(`flags.${k} must be ${FLAGS[k]}`);
    else if (k === 'infinite') for (const w of v) if (!INFINITE.includes(w.toLowerCase())) e.push(`flags.infinite ${w}`);
  }
  for (const k of ['mk', 'netmk']) if (isInt(s[k]) && (s[k] < 0 || s[k] > 3)) e.push(`${k} ${s[k]} must be 0 to 3`);
  if (isInt(s.elites) && (s.elites < 0 || s.elites > 40)) e.push(`elites ${s.elites} must be 0 to 40`);
  if (isInt(s.level) && (s.level < 0 || s.level > 5)) e.push(`level ${s.level} must be 0 to 5`);
  if (isInt(s.wave) && (s.wave < 0 || s.wave > 5)) e.push(`wave ${s.wave} must be 0 to 5`);
  if (typeof s.loadout === 'string' && s.loadout && !PRESETS.includes(s.loadout)) e.push(`loadout ${s.loadout}`);
  if (typeof s.camera === 'string' && s.camera && !CAMERAS.includes(s.camera)) e.push(`camera ${s.camera}`);
  if (Array.isArray(s.hand) && s.hand.length && (s.hand.length !== 3 || !s.hand.every(p => [0, 1, 4, 5].includes(p)))) e.push('hand must be three of 0, 1, 4, 5');
  if (Array.isArray(s.spawns)) for (const sp of s.spawns) if (typeof sp === 'string' && !KINDS.includes(sp.trim().split(/\s+/)[0].toLowerCase())) e.push(`spawn ${sp}`);
  const lines = [...(Array.isArray(s.commands) ? s.commands : []), ...(Array.isArray(s.script) ? s.script.map(x => x && x.cmd) : [])];
  for (const l of lines) if (typeof l === 'string') for (const part of l.split(';')) {
    const w = part.trim().split(/\s+/)[0].toLowerCase();
    if (w && !COMMANDS.includes(w)) e.push(`command ${w} is not a console command`);
  }
  return e.map(m => `${file}: ${m}`);
}

let n = 0; const t = (name, fn) => { fn(); n++; };

t('the field list matches DevScenario.cs', () => {
  for (const f of Object.keys(FIELDS)) assert.match(scenarioCs, new RegExp(`public [\\w<>]+ [^;=]*\\b${f}\\b`), `DevScenario.cs has no field ${f}`);
});
t('the console registers the QA commands', () => {
  for (const c of ['mk', 'item', 'setup', 'scenarios', 'scenario', 'check', 'spawn', 'wave', 'killall']) assert.ok(COMMANDS.includes(c), `no console command ${c}`);
});

export const REPRO_NAME = /^\d{4}-\d{2}-\d{2}-QA-\d+\.json$/, PLAN_NAME = /^\d{4}-\d{2}-\d{2}-[a-z0-9]+(-[a-z0-9]+)*\.json$/;
for (const [dir, kind] of [[BUILTIN, 'builtin'], [REPRO, 'repro'], [PLANS, 'plan']]) {
  if (!fs.existsSync(dir)) continue;
  for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.json'))) {
    t(`${path.relative(ROOT, dir)}/${f}`, () => {
      const s = JSON.parse(fs.readFileSync(path.join(dir, f), 'utf8'));
      assert.deepEqual(validateScenario(s, f), []);
      if (kind === 'builtin') assert.equal(s.name, f.replace(/\.json$/, ''), `${f} must be named by its file`);
      else if (kind === 'repro') assert.match(f, REPRO_NAME, `${f}: a repro is <date>-QA-n.json`);
      else assert.match(f, PLAN_NAME, `${f}: a break-plan scenario is <date>-<slug>.json`);
    });
  }
}

// The validator catches what it should.
t('a good scenario passes', () => assert.deepEqual(validateScenario({ name: 'x', level: 3, wave: 4, mk: 3, elites: 10, items: ['rail'], check: true, flags: { god: true, infinite: ['heat'] }, commands: ['killall; check'], script: [{ t: 1, cmd: 'wave 5' }] }), []));
t('an unknown field fails', () => assert.match(validateScenario({ frame: 'longshot' }).join(), /unknown field frame/));
t('mk is 0 to 3', () => assert.match(validateScenario({ mk: 4 }).join(), /mk 4/));
t('an unknown command fails', () => assert.match(validateScenario({ commands: ['frobnicate 3'] }).join(), /frobnicate/));
t('a wrong type fails', () => assert.match(validateScenario({ elites: '10' }).join(), /elites must be int/));
t('plan and repro names', () => { assert.match('2026-11-18-extract-order.json', PLAN_NAME); assert.match('2026-11-18-QA-3.json', REPRO_NAME); assert.doesNotMatch('extract.json', PLAN_NAME); });
console.log(`scenario-check: ${n} checks pass`);
